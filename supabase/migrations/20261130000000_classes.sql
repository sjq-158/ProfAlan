-- Classes. Instructors create a class with a join code, students join with the code, and each
-- published quiz is a level on its class's path. Apply after 20261127000000_profalan_schema.sql.

create table public.classes (
    id uuid primary key default gen_random_uuid(),
    instructor_id uuid not null default auth.uid() references auth.users on delete cascade,
    instructor_name text not null default '',
    name text not null check (char_length(name) between 1 and 120),
    join_code text not null unique check (join_code ~ '^[A-Z2-9]{6}$'),
    created_at timestamptz not null default now()
);

create table public.class_members (
    class_id uuid not null references public.classes on delete cascade,
    student_id uuid not null default auth.uid() references auth.users on delete cascade,
    student_name text not null default '',
    joined_at timestamptz not null default now(),
    primary key (class_id, student_id)
);

create index class_members_student_idx on public.class_members (student_id);

create function public.is_class_member(p_class_id uuid)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
    select exists (select 1 from public.class_members where class_id = p_class_id and student_id = auth.uid());
$$;

create function public.is_class_instructor(p_class_id uuid)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
    select exists (select 1 from public.classes where id = p_class_id and instructor_id = auth.uid());
$$;

alter table public.classes enable row level security;

create policy "Instructors and members read a class"
    on public.classes for select to authenticated
    using (instructor_id = auth.uid() or public.is_class_member(id));
create policy "Instructors create classes"
    on public.classes for insert to authenticated
    with check (instructor_id = auth.uid() and public.is_instructor());
create policy "Instructors rename their classes"
    on public.classes for update to authenticated
    using (instructor_id = auth.uid())
    with check (instructor_id = auth.uid());
create policy "Instructors delete their classes"
    on public.classes for delete to authenticated
    using (instructor_id = auth.uid());

alter table public.class_members enable row level security;

-- Rows are only inserted by join_class, so there is no insert policy.
create policy "Students see their memberships; instructors see their rosters"
    on public.class_members for select to authenticated
    using (student_id = auth.uid() or public.is_class_instructor(class_id));
create policy "Students leave; instructors remove"
    on public.class_members for delete to authenticated
    using (student_id = auth.uid() or public.is_class_instructor(class_id));

-- A student cannot read a class before joining it, so the lookup by code happens here.
create function public.join_class(p_code text)
returns setof public.classes
language plpgsql
security definer
set search_path = ''
as $$
declare
    target public.classes;
begin
    select * into target from public.classes where join_code = upper(trim(p_code));
    if not found then
        raise exception 'No class uses that code.' using errcode = 'P0002';
    end if;

    insert into public.class_members (class_id, student_id, student_name)
    values (target.id, auth.uid(), coalesce((select display_name from public.profiles where id = auth.uid()), ''))
    on conflict do nothing;

    return next target;
end;
$$;

revoke execute on function public.join_class(text) from public, anon;
grant execute on function public.join_class(text) to authenticated;

-- Quizzes belong to a class and sit at a position on its path. A quiz without a class is a
-- student's private practice problem.
alter table public.quizzes
    add column class_id uuid references public.classes on delete cascade,
    add column position integer not null default 0;

create index quizzes_class_idx on public.quizzes (class_id, position);

drop policy "Published quizzes and your own are readable" on public.quizzes;
create policy "Class members read published quizzes; authors read their own"
    on public.quizzes for select to authenticated
    using (author_id = auth.uid() or (is_published and class_id is not null and public.is_class_member(class_id)));

drop policy "Authors create quizzes" on public.quizzes;
create policy "Authors create quizzes"
    on public.quizzes for insert to authenticated
    with check (
        author_id = auth.uid()
        and (class_id is null or public.is_class_instructor(class_id))
        and (not is_published or (class_id is not null and public.is_instructor()))
    );

drop policy "Authors update their quizzes" on public.quizzes;
create policy "Authors update their quizzes"
    on public.quizzes for update to authenticated
    using (author_id = auth.uid())
    with check (
        author_id = auth.uid()
        and (class_id is null or public.is_class_instructor(class_id))
        and (not is_published or (class_id is not null and public.is_instructor()))
    );

drop policy "Visible cases are readable; hidden cases only by the author" on public.quiz_test_cases;
create policy "Visible cases are readable; hidden cases only by the author"
    on public.quiz_test_cases for select to authenticated
    using (
        exists (
            select 1 from public.quizzes q
            where q.id = quiz_id
              and (q.author_id = auth.uid()
                   or (q.is_published and not is_hidden and q.class_id is not null and public.is_class_member(q.class_id)))
        )
    );

create or replace function public.grading_cases(p_quiz_id uuid)
returns setof public.quiz_test_cases
language sql
stable
security definer
set search_path = ''
as $$
    select c.*
    from public.quiz_test_cases c
    join public.quizzes q on q.id = c.quiz_id
    where c.quiz_id = p_quiz_id
      and (q.author_id = auth.uid() or (q.is_published and q.class_id is not null and public.is_class_member(q.class_id)))
    order by c.position;
$$;

drop policy "Students submit to quizzes they can see" on public.submissions;
create policy "Students submit to quizzes they can see"
    on public.submissions for insert to authenticated
    with check (
        student_id = auth.uid()
        and exists (
            select 1 from public.quizzes q
            where q.id = quiz_id
              and (q.author_id = auth.uid() or (q.is_published and q.class_id is not null and public.is_class_member(q.class_id)))
        )
    );
