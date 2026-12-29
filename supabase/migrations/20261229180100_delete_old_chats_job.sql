-- Every night at 03:15 GMT: delete chats that were not used for 90 days
create extension if not exists pg_cron;

select cron.schedule(
    'delete-old-chats',
    '15 3 * * *',
    $$ select private.delete_old_chats() $$
);
