-- Ask VBC: "My chats" tables
-- Run once in Supabase: SQL Editor -> New query -> paste all of this -> Run.
--
-- Picture it as a filing cabinet:
--   chats    = one folder per conversation (with a title)
--   messages = the pages inside each folder (question or answer)
-- Row Level Security (RLS) is the lock: each student can only open their own folders.

-- 1. One row per conversation
create table if not exists public.chats (
    id          uuid primary key default gen_random_uuid(),
    user_id     uuid not null default auth.uid() references auth.users (id) on delete cascade,
    title       text not null check (char_length(title) between 1 and 100),
    created_at  timestamptz not null default now(),
    updated_at  timestamptz not null default now()
);

-- 2. One row per message inside a conversation
create table if not exists public.messages (
    id          bigint generated always as identity primary key,
    chat_id     uuid not null references public.chats (id) on delete cascade,
    user_id     uuid not null default auth.uid() references auth.users (id) on delete cascade,
    role        text not null check (role in ('user', 'assistant')),
    content     text not null check (char_length(content) between 1 and 5000),
    source      text,
    created_at  timestamptz not null default now()
);

-- Make "show my chats" and "open this chat" fast
create index if not exists chats_user_id_idx on public.chats (user_id, updated_at desc);
create index if not exists messages_chat_id_idx on public.messages (chat_id, id);

-- 3. Turn the lock on
alter table public.chats enable row level security;
alter table public.messages enable row level security;

-- 4. The rules of the lock: logged-in students see and change only their own rows
drop policy if exists "Students manage their own chats" on public.chats;
create policy "Students manage their own chats"
    on public.chats for all
    to authenticated
    using (user_id = (select auth.uid()))
    with check (user_id = (select auth.uid()));

drop policy if exists "Students manage their own messages" on public.messages;
create policy "Students manage their own messages"
    on public.messages for all
    to authenticated
    using (user_id = (select auth.uid()))
    with check (
        user_id = (select auth.uid())
        -- and the message must go into one of the student's OWN chats
        and exists (
            select 1 from public.chats c
            where c.id = chat_id and c.user_id = (select auth.uid())
        )
    );

-- 5. Logged-in students may use these tables (RLS above still limits WHICH rows).
--    Visitors who are not logged in get nothing.
revoke all on public.chats, public.messages from anon;
grant select, insert, update, delete on public.chats, public.messages to authenticated;
