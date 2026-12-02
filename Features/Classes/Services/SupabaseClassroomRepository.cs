using System.Text.Json.Serialization;
using ProfAlan.Features.Auth.Services;
using ProfAlan.Features.Classes.Models;
using ProfAlan.Shared.Supabase;

namespace ProfAlan.Features.Classes.Services;

/// <summary>
/// Row level security limits each user to classes they teach or have joined. Students cannot
/// read a class before joining, so joining goes through the join_class database function.
/// </summary>
public sealed class SupabaseClassroomRepository(SupabaseRest db, AuthSession auth) : IClassroomRepository
{
    private const string Columns = "id,name,join_code,instructor_id,instructor_name,created_at";

    private sealed record CountRow([property: JsonPropertyName("count")] int Count);

    private sealed record ClassRow(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("join_code")] string JoinCode,
        [property: JsonPropertyName("instructor_id")] string? InstructorId,
        [property: JsonPropertyName("instructor_name")] string InstructorName,
        [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt,
        [property: JsonPropertyName("class_members")] List<CountRow>? Members);

    private sealed record ClassWrite(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("join_code")] string JoinCode,
        [property: JsonPropertyName("instructor_name")] string InstructorName);

    private sealed record MemberRow(
        [property: JsonPropertyName("student_id")] string StudentId,
        [property: JsonPropertyName("student_name")] string StudentName,
        [property: JsonPropertyName("joined_at")] DateTimeOffset JoinedAt);

    public async Task<IReadOnlyList<Classroom>> MyClassesAsync()
    {
        if (auth.Current is null) return [];
        var rows = await db.SelectAsync<ClassRow>($"classes?select={Columns},class_members(count)&order=created_at");
        return rows.Select(ToModel).ToList();
    }

    public async Task<Classroom> CreateAsync(string name)
    {
        // A fresh code can collide with an existing one; the unique constraint rejects it and we try another.
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                var row = await db.UpsertAsync<ClassRow>($"classes?select={Columns}",
                    new ClassWrite(Guid.NewGuid(), name.Trim(), JoinCodes.New(), auth.Current?.DisplayName ?? ""));
                return ToModel(row);
            }
            catch (SupabaseException ex) when (attempt < 2 && ex.Message.Contains("join_code", StringComparison.OrdinalIgnoreCase))
            {
            }
        }
    }

    public async Task<Classroom> JoinAsync(string joinCode)
    {
        if (!JoinCodes.IsWellFormed(joinCode)) throw new ClassroomException("Class codes are six letters and digits, like K7Q2MD.");
        try
        {
            var rows = await db.RpcAsync<ClassRow>("join_class", new { p_code = JoinCodes.Normalize(joinCode) });
            return rows.Count > 0 ? ToModel(rows[0]) : throw new ClassroomException("No class uses that code.");
        }
        catch (SupabaseException ex) when (ex.Message.Contains("No class", StringComparison.OrdinalIgnoreCase))
        {
            throw new ClassroomException("No class uses that code. Check it with your instructor.");
        }
    }

    private sealed record ClassRename([property: JsonPropertyName("name")] string Name);

    public Task RenameAsync(Guid classId, string name) =>
        db.PatchAsync($"classes?id=eq.{classId}", new ClassRename(name.Trim()));

    public Task RemoveMemberAsync(Guid classId, string studentId) =>
        db.DeleteAsync($"class_members?class_id=eq.{classId}&student_id=eq.{studentId}");

    public Task LeaveAsync(Guid classId) =>
        db.DeleteAsync($"class_members?class_id=eq.{classId}&student_id=eq.{auth.Current?.UserId}");

    public Task DeleteAsync(Guid classId) => db.DeleteAsync($"classes?id=eq.{classId}");

    public async Task<IReadOnlyList<ClassMember>> MembersAsync(Guid classId)
    {
        var rows = await db.SelectAsync<MemberRow>($"class_members?select=student_id,student_name,joined_at&class_id=eq.{classId}&order=joined_at");
        return rows.Select(r => new ClassMember(r.StudentId, r.StudentName, r.JoinedAt)).ToList();
    }

    private static Classroom ToModel(ClassRow r) => new()
    {
        Id = r.Id,
        Name = r.Name,
        JoinCode = r.JoinCode,
        InstructorId = r.InstructorId,
        InstructorName = r.InstructorName,
        CreatedAt = r.CreatedAt,
        MemberCount = r.Members is { Count: > 0 } m ? m[0].Count : 0
    };
}
