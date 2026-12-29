-- Ask VBC: saved chats
-- A chat has many messages. One message = one question and its answer.
-- Every student can only see and delete their own chats.

-- Things in "private" are never reachable from the app
create schema if not exists private;
revoke all on schema private from public;

-- ---------------------------------------------------------------- Tables

create table public.chats (
    id          uuid primary key default gen_random_uuid(),
    user_id     uuid not null default auth.uid() references auth.users (id) on delete cascade,
    title       text not null check (char_length(title) between 1 and 120),
    created_at  timestamptz not null default now(),
    updated_at  timestamptz not null default now()
);

create table public.messages (
    id          bigint generated always as identity primary key,
    chat_id     uuid not null references public.chats (id) on delete cascade,
    question    text not null check (char_length(question) between 1 and 1000),
    answer      text not null check (char_length(answer) between 1 and 4000),
    language    text not null check (language in ('EN', 'LT')),
    source      text not null check (source in ('Kie', 'Ollama', 'PlainFaq', 'NotSure')),
    card_id     integer,                 -- the Id in faq.json, empty when no card was used
    created_at  timestamptz not null default now()
);

create index chats_by_user on public.chats (user_id, updated_at desc);
create index chats_by_age on public.chats (updated_at);
create index messages_by_chat on public.messages (chat_id, id);

-- ---------------------------------------------------------------- What the app may do
-- Take everything away first, then give back only what is needed.
-- "authenticated" = signed in, "anon" = not signed in (gets nothing)

revoke all on public.chats, public.messages from public, anon, authenticated;

grant select, delete           on public.chats    to authenticated;
grant insert (id, title)       on public.chats    to authenticated;
grant update (title)           on public.chats    to authenticated;

grant select                   on public.messages to authenticated;
grant insert (chat_id, question, answer, language, source, card_id)
                               on public.messages to authenticated;
-- Messages cannot be changed. They are deleted together with their chat.

-- ---------------------------------------------------------------- Whose rows (Row Level Security)

alter table public.chats    enable row level security;
alter table public.messages enable row level security;

create policy "Students see their own chats" on public.chats
    for select to authenticated using ((select auth.uid()) = user_id);

create policy "Students start their own chats" on public.chats
    for insert to authenticated with check ((select auth.uid()) = user_id);

create policy "Students rename their own chats" on public.chats
    for update to authenticated
    using ((select auth.uid()) = user_id) with check ((select auth.uid()) = user_id);

create policy "Students delete their own chats" on public.chats
    for delete to authenticated using ((select auth.uid()) = user_id);

create policy "Students see messages in their own chats" on public.messages
    for select to authenticated
    using (chat_id in (select id from public.chats where user_id = (select auth.uid())));

create policy "Students add messages to their own chats" on public.messages
    for insert to authenticated
    with check (chat_id in (select id from public.chats where user_id = (select auth.uid())));

-- ---------------------------------------------------------------- Newest chat first
-- A new message moves its chat to the top of the list

create function private.touch_chat() returns trigger
language plpgsql security definer set search_path = '' as $$
begin
    update public.chats set updated_at = now() where id = new.chat_id;
    return new;
end;
$$;

create trigger touch_chat after insert on public.messages
    for each row execute function private.touch_chat();

-- ---------------------------------------------------------------- Who may sign up
-- Switch it on in the dashboard: Authentication > Hooks > Before User Created

create table private.allowed_email_domains (
    domain text primary key check (domain = lower(domain))
);

-- CHECK WITH THE COLLEGE: which address endings do students have?
insert into private.allowed_email_domains (domain) values ('kolegija.lt'), ('vvk.lt');

create function private.check_sign_up(event jsonb) returns jsonb
language plpgsql set search_path = '' as $$
declare
    -- Everything after the last @
    email_domain text := lower(substring(event -> 'user' ->> 'email' from '@([^@]+)$'));
begin
    if exists (select 1 from private.allowed_email_domains where domain = email_domain) then
        return '{}'::jsonb;
    end if;

    return jsonb_build_object('error', jsonb_build_object(
        'http_code', 403,
        'message', 'Please use your VBC email address.'));
end;
$$;

-- Only the Supabase sign-in service may use this
grant usage on schema private to supabase_auth_admin;
grant select on private.allowed_email_domains to supabase_auth_admin;

-- ---------------------------------------------------------------- Delete old chats
-- The next script runs this every night

create function private.delete_old_chats() returns integer
language plpgsql set search_path = '' as $$
declare
    deleted integer;
begin
    delete from public.chats where updated_at < now() - interval '90 days';
    get diagnostics deleted = row_count;
    return deleted;
end;
$$;

-- ---------------------------------------------------------------- What is missing in the FAQ
-- For staff, in the dashboard only. Shows no student and no exact time.

create view private.unanswered_questions as
    select date_trunc('week', created_at)::date as week, language, question
    from public.messages
    where source = 'NotSure';

-- Nobody else may run these functions
revoke execute on all functions in schema private from public, anon, authenticated;
grant execute on function private.check_sign_up(jsonb) to supabase_auth_admin;
