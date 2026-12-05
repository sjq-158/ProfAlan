-- A deadline per activity. Apply after 20261205000000_class_activities.sql.
-- due_at is null for an activity that stays open; after it passes, students can no longer submit or change answers.

alter table public.class_activities add column due_at timestamptz;

create or replace function public.submit_answer(p_question_id uuid, p_answer text)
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
    if exists (select 1 from public.class_activities where id = question.activity_id and due_at is not null and due_at <= now()) then
        raise exception 'The deadline for this activity has passed.' using errcode = '42501';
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
