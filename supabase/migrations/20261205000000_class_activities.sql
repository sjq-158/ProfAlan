-- Activities, topics, and column names that follow the ERD. Apply after 20261203000000_class_questions.sql.
--
--   classes            1 ── *  class_activities   (a teacher creates an activity first)
--   class_activities   1 ── *  class_questions    (each question sits in one activity and one topic)
--   class_questions    1 ── 1  class_answer_keys
--   class_questions    1 ── *  class_answers      (one per student)
--   classes            1 ── *  class_members      (students)
--
-- The teacher is teacher_id everywhere and the student is student_id. Existing questions are moved
-- into one activity per class, so nothing is lost.

-- The class's teacher.
alter table public.classes rename column instructor_id to teacher_id;
alter table public.classes rename column instructor_name to teacher_name;

alter function public.is_class_instructor(uuid) rename to is_class_teacher;

create or replace function public.is_class_teacher(p_class_id uuid)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
    select exists (select 1 from public.classes where id = p_class_id and teacher_id = auth.uid());
$$;

-- Activities.
create table public.class_activities (
    id uuid primary key default gen_random_uuid(),
    class_id uuid not null references public.classes on delete cascade,
    teacher_id uuid not null default auth.uid() references auth.users on delete cascade,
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
    using (public.is_class_teacher(class_id) or public.is_class_member(class_id));
create policy "Teachers add activities"
    on public.class_activities for insert to authenticated
    with check (teacher_id = auth.uid() and public.is_class_teacher(class_id));
create policy "Teachers edit activities"
    on public.class_activities for update to authenticated
    using (public.is_class_teacher(class_id))
    with check (public.is_class_teacher(class_id));
create policy "Teachers delete activities"
    on public.class_activities for delete to authenticated
    using (public.is_class_teacher(class_id));

-- Questions: written by the teacher, in an activity, under one of the fourteen topics.
alter table public.class_questions rename column author_id to teacher_id;
alter table public.class_questions drop column sample_id;
alter table public.class_questions
    add column activity_id uuid references public.class_activities on delete cascade,
    add column topic text not null default 'L1' check (topic ~ '^L([1-9]|1[0-4])$');
alter table public.class_questions alter column topic drop default;

insert into public.class_activities (class_id, teacher_id, title)
select distinct on (q.class_id) q.class_id, c.teacher_id, 'Activity 1'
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
    with check (teacher_id = auth.uid() and public.is_class_teacher(class_id)
        and exists (select 1 from public.class_activities a where a.id = activity_id and a.class_id = class_questions.class_id));
create policy "Teachers edit questions"
    on public.class_questions for update to authenticated
    using (public.is_class_teacher(class_id))
    with check (public.is_class_teacher(class_id)
        and exists (select 1 from public.class_activities a where a.id = activity_id and a.class_id = class_questions.class_id));

-- check_answer called the old function by name, so it is redefined with the new one.
create or replace function public.check_answer(p_answer_id uuid, p_correct boolean, p_points integer, p_feedback text)
returns setof public.class_answers
language plpgsql
security definer
set search_path = ''
as $$
declare
    max_points integer;
begin
    select q.points into max_points
    from public.class_answers a join public.class_questions q on q.id = a.question_id
    where a.id = p_answer_id and public.is_class_teacher(a.class_id);
    if max_points is null then
        raise exception 'Only the class teacher can check this answer.' using errcode = '42501';
    end if;
    if p_points < 0 or p_points > max_points then
        raise exception 'Points must be between 0 and %.', max_points using errcode = '22023';
    end if;

    return query
    update public.class_answers
    set is_correct = p_correct, points_awarded = p_points, feedback = coalesce(p_feedback, ''), checked_at = now()
    where id = p_answer_id
    returning *;
end;
$$;
