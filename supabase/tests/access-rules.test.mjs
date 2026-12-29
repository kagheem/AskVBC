// Tests the database script on a small Postgres that runs inside Node.
// No Supabase project and no internet needed. Run "npm install" once, then "npm test".
import { PGlite } from '@electric-sql/pglite';
import { after, before, beforeEach, test } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';

const script = new URL('../migrations/20261229180000_chat_history.sql', import.meta.url);

const ANNA = 'aaaaaaaa-0000-4000-8000-000000000001';
const BEN = 'bbbbbbbb-0000-4000-8000-000000000002';
const ANNAS_CHAT = 'aaaaaaaa-0000-4000-8000-00000000000c';
const BENS_CHAT = 'bbbbbbbb-0000-4000-8000-00000000000c';

const db = new PGlite();

// The parts of Supabase that the script needs. The "grant all" lines copy the
// open defaults of older projects, to prove that our script closes them.
const fakeSupabase = `
  create role anon; create role authenticated; create role supabase_auth_admin;
  create schema auth;
  create table auth.users (id uuid primary key, email text);
  create function auth.uid() returns uuid language sql stable as
    $$ select nullif(current_setting('test.user', true), '')::uuid $$;
  grant usage on schema auth, public to anon, authenticated;
  alter default privileges in schema public grant all on tables to anon, authenticated;
  alter default privileges in schema public grant all on sequences to anon, authenticated;`;

// Runs SQL the way Supabase does it for this kind of user
async function as(role, user, sql) {
  await db.exec(`select set_config('test.user', '${user ?? ''}', false); set role ${role}`);
  try {
    return await db.query(sql);
  } finally {
    await db.exec('reset role');
  }
}

const student = (user, sql) => as('authenticated', user, sql);
const refused = (promise) => assert.rejects(promise, /permission denied|row-level security|violates/);
const count = async (table) => (await db.query(`select count(*)::int as n from ${table}`)).rows[0].n;
const addMessage = (chat, question = 'Q', source = 'Kie') =>
  `insert into messages (chat_id, question, answer, language, source)
   values ('${chat}', '${question}', 'A', 'EN', '${source}')`;

before(async () => {
  await db.exec(fakeSupabase);
  await db.exec(fs.readFileSync(script, 'utf8'));
});

// Every test starts with two students who have one chat with one message each
beforeEach(async () => {
  await db.exec(`delete from auth.users; insert into auth.users values ('${ANNA}', 'anna@vvk.lt'), ('${BEN}', 'ben@vvk.lt')`);
  await student(ANNA, `insert into chats (id, title) values ('${ANNAS_CHAT}', 'Fees')`);
  await student(BEN, `insert into chats (id, title) values ('${BENS_CHAT}', 'Visa')`);
  await student(ANNA, addMessage(ANNAS_CHAT));
  await student(BEN, addMessage(BENS_CHAT));
});

after(() => db.close());

test('students see only their own chats and messages', async () => {
  assert.deepEqual((await student(ANNA, 'select id from chats')).rows, [{ id: ANNAS_CHAT }]);
  assert.deepEqual((await student(ANNA, 'select chat_id from messages')).rows, [{ chat_id: ANNAS_CHAT }]);
  assert.equal((await student(ANNA, `select * from messages where chat_id = '${BENS_CHAT}'`)).rows.length, 0);
});

test('students cannot write into, rename or delete the chat of someone else', async () => {
  await refused(student(ANNA, addMessage(BENS_CHAT)));
  assert.equal((await student(ANNA, `update chats set title = 'x' where id = '${BENS_CHAT}'`)).affectedRows, 0);
  assert.equal((await student(ANNA, `delete from chats where id = '${BENS_CHAT}'`)).affectedRows, 0);
});

test('students cannot create a chat for someone else or give one away', async () => {
  await refused(student(ANNA, `insert into chats (title, user_id) values ('x', '${BEN}')`));
  await refused(student(ANNA, `update chats set user_id = '${BEN}'`));
});

test('saved messages cannot be changed or deleted one by one', async () => {
  await refused(student(ANNA, `update messages set answer = 'fake'`));
  await refused(student(ANNA, 'delete from messages'));
  await refused(student(ANNA, 'truncate chats cascade'));
});

test('students can rename and delete their own chat, with its messages', async () => {
  assert.equal((await student(ANNA, `update chats set title = 'New'`)).affectedRows, 1);
  assert.equal((await student(ANNA, 'delete from chats')).affectedRows, 1);
  assert.equal(await count('messages'), 1);   // only the message of Ben is left
});

test('without signing in, nothing is possible', async () => {
  for (const sql of ['select * from chats', 'select * from messages', 'delete from chats',
    `insert into chats (title) values ('x')`, addMessage(ANNAS_CHAT)]) {
    await refused(as('anon', null, sql));
  }
  assert.equal((await student(null, 'select * from chats')).rows.length, 0);
});

test('wrong data is refused', async () => {
  await refused(student(ANNA, `insert into chats (title) values ('')`));
  await refused(student(ANNA, addMessage(ANNAS_CHAT, 'x'.repeat(1001))));
  await refused(student(ANNA, addMessage(ANNAS_CHAT, 'Q', 'Bing')));
});

test('students cannot reach the private part', async () => {
  for (const role of ['anon', 'authenticated']) {
    await refused(as(role, ANNA, 'select * from private.unanswered_questions'));
    await refused(as(role, ANNA, 'select * from private.allowed_email_domains'));
    await refused(as(role, ANNA, 'select private.delete_old_chats()'));
    await refused(as(role, ANNA, `select private.check_sign_up('{}')`));
  }
});

test('only VBC email addresses can sign up', async () => {
  const allowed = async (email) => {
    const event = JSON.stringify({ user: { email } });
    const result = await as('supabase_auth_admin', null, `select private.check_sign_up('${event}') as r`);
    return !result.rows[0].r.error;
  };
  for (const email of ['s@vvk.lt', 'S@Kolegija.LT']) assert.equal(await allowed(email), true, email);
  for (const email of ['s@gmail.com', 's@vvk.lt.evil.com', 's@evilvvk.lt', '"s@vvk.lt"@evil.com', '', null]) {
    assert.equal(await allowed(email), false, String(email));
  }
});

test('the sign-in service cannot read chats', async () => {
  await refused(as('supabase_auth_admin', null, 'select * from public.chats'));
});

test('chats are deleted after 90 days without a new message', async () => {
  await db.exec(`update chats set updated_at = now() - interval '91 days' where id = '${ANNAS_CHAT}'`);
  await db.exec(`update chats set updated_at = now() - interval '89 days' where id = '${BENS_CHAT}'`);
  await db.query('select private.delete_old_chats()');
  assert.deepEqual((await db.query('select id from chats')).rows, [{ id: BENS_CHAT }]);
});

test('a new message keeps an old chat alive', async () => {
  await db.exec(`update chats set updated_at = now() - interval '91 days'`);
  await student(ANNA, addMessage(ANNAS_CHAT));
  await db.query('select private.delete_old_chats()');
  assert.deepEqual((await db.query('select id from chats')).rows, [{ id: ANNAS_CHAT }]);
});

test('staff see unanswered questions without the student', async () => {
  await student(BEN, addMessage(BENS_CHAT, 'Is there parking?', 'NotSure'));
  const { rows } = await db.query('select * from private.unanswered_questions');
  assert.equal(rows.length, 1);
  assert.deepEqual(Object.keys(rows[0]), ['week', 'language', 'question']);
});

test('deleting an account deletes its chats', async () => {
  await db.exec(`delete from auth.users where id = '${ANNA}'`);
  assert.equal(await count('chats'), 1);
  assert.equal(await count('messages'), 1);
});
