-- Activities group a class's questions: a teacher creates an activity first, then adds questions
-- to it. Apply after 20261203000000_class_questions.sql. Existing questions are moved into one
-- activity per class, so nothing is lost.

create table public.class_activities (
    id uuid primary key default gen_random_uuid(),
    class_id uuid not null references public.classes on delete cascade,
    author_id uuid not null default auth.uid() references auth.users on delete cascade,
    position integer not null default 0,
    title text not null check (char_length(title) between 1 and 160),
    instructions text not null default '' check (char_length(instructions) <= 4000),
    created_at timestamptz not null default now(),
    updated_at timestamptz not null default now()
);

create index class_activities_class_idx on public.class_activities (class_id, position);
alter table public.class_activities enable row level security;

create policy "Teachers and members see the class's activities"
    on public.class_activities for select to authenticated
    using (public.is_class_instructor(class_id) or public.is_class_member(class_id));
create policy "Teachers add activities"
    on public.class_activities for insert to authenticated
    with check (author_id = auth.uid() and public.is_class_instructor(class_id));
create policy "Teachers edit activities"
    on public.class_activities for update to authenticated
    using (public.is_class_instructor(class_id))
    with check (public.is_class_instructor(class_id));
create policy "Teachers delete activities"
    on public.class_activities for delete to authenticated
    using (public.is_class_instructor(class_id));

alter table public.class_questions add column activity_id uuid references public.class_activities on delete cascade;

insert into public.class_activities (class_id, author_id, title)
select distinct on (q.class_id) q.class_id, c.instructor_id, 'Activity 1'
from public.class_questions q join public.classes c on c.id = q.class_id;

update public.class_questions q
set activity_id = a.id
from public.class_activities a
where a.class_id = q.class_id and q.activity_id is null;

alter table public.class_questions alter column activity_id set not null;
create index class_questions_activity_idx on public.class_questions (activity_id, position);

-- A question must sit in an activity of its own class.
drop policy "Teachers add questions" on public.class_questions;
drop policy "Teachers edit questions" on public.class_questions;

create policy "Teachers add questions"
    on public.class_questions for insert to authenticated
    with check (author_id = auth.uid() and public.is_class_instructor(class_id)
        and exists (select 1 from public.class_activities a where a.id = activity_id and a.class_id = class_questions.class_id));
create policy "Teachers edit questions"
    on public.class_questions for update to authenticated
    using (public.is_class_instructor(class_id))
    with check (public.is_class_instructor(class_id)
        and exists (select 1 from public.class_activities a where a.id = activity_id and a.class_id = class_questions.class_id));
