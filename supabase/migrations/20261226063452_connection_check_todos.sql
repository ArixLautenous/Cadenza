-- Temporary verification table to confirm Supabase Data API + RLS connectivity
CREATE TABLE IF NOT EXISTS public.todos (
    id bigint PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    title text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now()
);

ALTER TABLE public.todos ENABLE ROW LEVEL SECURITY;

GRANT SELECT ON TABLE public.todos TO anon, authenticated;

DROP POLICY IF EXISTS "Allow anyone to read todos" ON public.todos;
CREATE POLICY "Allow anyone to read todos"
    ON public.todos
    FOR SELECT
    TO anon, authenticated
    USING (true);

INSERT INTO public.todos (title)
VALUES ('Kết nối Cadenza với Supabase Cloud thành công!');
