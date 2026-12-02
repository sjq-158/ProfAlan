-- Class questions checked by the teacher. Teachers post questions worth a number of points
-- (often diagrams), students submit one answer each, and the teacher marks it correct or
-- incorrect and awards points. Apply after 20261130000000_classes.sql.
--
-- This replaces the auto-graded quiz levels, so their tables are removed.

drop function if exists public.grading_cases(uuid);
drop table if exists public.submissions;
drop table if exists public.quiz_test_cases;
drop table if exists public.quizzes;

create table public.class_questions (
    id uuid primary key default gen_random_uuid(),
    class_id uuid not null references public.classes on delete cascade,
    author_id uuid not null default auth.uid() references auth.users on delete cascade,
    position integer not null default 0,
    title text not null check (char_length(title) between 1 and 160),
    prompt text not null check (char_length(prompt) between 1 and 4000),
    answer_kind text not null check (answer_kind in ('dfa', 'nfa', 'pda', 'turing', 'regex', 'grammar', 'regular_grammar', 'text')),
    alphabet text not null check (char_length(alphabet) between 1 and 16),
    points integer not null check (points between 1 and 100),
    sample_id text,
    is_published boolean not null default false,
    created_at timestamptz not null default now(),
    updated_at timestamptz not null default now()
);

create index class_questions_class_idx on public.class_questions (class_id, position);
alter table public.class_questions enable row level security;

create policy "Teachers see their questions; members see published ones"
    on public.class_questions for select to authenticated
    using (public.is_class_instructor(class_id) or (is_published and public.is_class_member(class_id)));
create policy "Teachers add questions"
    on public.class_questions for insert to authenticated
    with check (author_id = auth.uid() and public.is_class_instructor(class_id));
create policy "Teachers edit questions"
    on public.class_questions for update to authenticated
    using (public.is_class_instructor(class_id))
    with check (public.is_class_instructor(class_id));
create policy "Teachers delete questions"
    on public.class_questions for delete to authenticated
    using (public.is_class_instructor(class_id));

-- The answer key has its own table, so a student who can read a question cannot read its key.
create table public.class_answer_keys (
    question_id uuid primary key references public.class_questions on delete cascade,
    key_text text not null default ''
);

alter table public.class_answer_keys enable row level security;

create policy "Only the teacher reads and writes the answer key"
    on public.class_answer_keys for all to authenticated
    using (exists (select 1 from public.class_questions q where q.id = question_id and public.is_class_instructor(q.class_id)))
    with check (exists (select 1 from public.class_questions q where q.id = question_id and public.is_class_instructor(q.class_id)));

create table public.class_answers (
    id uuid primary key default gen_random_uuid(),
    question_id uuid not null references public.class_questions on delete cascade,
    class_id uuid not null references public.classes on delete cascade,
    student_id uuid not null references auth.users on delete cascade,
    student_name text not null default '',
    answer text not null,
    submitted_at timestamptz not null default now(),
    is_correct boolean,
    points_awarded integer check (points_awarded >= 0),
    feedback text not null default '',
    checked_at timestamptz,
    unique (question_id, student_id)
);

create index class_answers_class_idx on public.class_answers (class_id, submitted_at desc);
alter table public.class_answers enable row level security;

-- Reads only. Students write through submit_answer and teachers through check_answer, so a
-- student can never set their own points.
create policy "Students read their answers; teachers read their class"
    on public.class_answers for select to authenticated
    using (student_id = auth.uid() or public.is_class_instructor(class_id));

create function public.submit_answer(p_question_id uuid, p_answer text)
returns setof public.class_answers
language plpgsql
security definer
set search_path = ''
as $$
declare
    question public.class_questions;
begin
    select * into question from public.class_questions where id = p_question_id;
    if not found or not question.is_published or not public.is_class_member(question.class_id) then
        raise exception 'This question is not open to you.' using errcode = '42501';
    end if;
    if exists (select 1 from public.class_answers where question_id = p_question_id and student_id = auth.uid() and checked_at is not null) then
        raise exception 'Your teacher already checked this answer, so it can no longer be changed.' using errcode = '42501';
    end if;

    return query
    insert into public.class_answers (question_id, class_id, student_id, student_name, answer)
    values (p_question_id, question.class_id, auth.uid(),
            coalesce((select display_name from public.profiles where id = auth.uid()), ''), p_answer)
    on conflict (question_id, student_id)
    do update set answer = excluded.answer, submitted_at = now()
    returning *;
end;
$$;

create function public.check_answer(p_answer_id uuid, p_correct boolean, p_points integer, p_feedback text)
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
    where a.id = p_answer_id and public.is_class_instructor(a.class_id);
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

revoke execute on function public.submit_answer(uuid, text) from public, anon;
grant execute on function public.submit_answer(uuid, text) to authenticated;
revoke execute on function public.check_answer(uuid, boolean, integer, text) from public, anon;
grant execute on function public.check_answer(uuid, boolean, integer, text) to authenticated;
