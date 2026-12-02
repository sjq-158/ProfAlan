using ProfAlan.Features.Auth.Services;
using ProfAlan.Features.Classes.Models;
using ProfAlan.Shared.Services;

namespace ProfAlan.Features.Classes.Services;

/// <summary>
/// Browser-only classes for demo mode. Shared by every demo account in this browser, so an
/// instructor account can create a class and a student account can join it with the code.
/// </summary>
public sealed class DemoClassroomRepository(BrowserStorage storage, AuthSession auth) : IClassroomRepository
{
    private const string ClassesKey = "profalan.demo.classes";
    private const string MembersKey = "profalan.demo.class-members";

    private sealed record Membership(Guid ClassId, string StudentId, string StudentName, DateTimeOffset JoinedAt);

    public async Task<IReadOnlyList<Classroom>> MyClassesAsync()
    {
        if (auth.Current is not { } me) return [];
        var classes = await ClassesAsync();
        var members = await MembershipsAsync();
        return classes
            .Where(c => c.InstructorId == me.UserId || members.Any(m => m.ClassId == c.Id && m.StudentId == me.UserId))
            .Select(c => WithCount(c, members))
            .OrderBy(c => c.CreatedAt)
            .ToList();
    }

    public async Task<Classroom> CreateAsync(string name)
    {
        var classes = await ClassesAsync();
        string code;
        do code = JoinCodes.New(); while (classes.Any(c => c.JoinCode == code));

        var created = new Classroom
        {
            Name = name.Trim(),
            JoinCode = code,
            InstructorId = auth.Current?.UserId,
            InstructorName = auth.Current?.DisplayName ?? ""
        };
        classes.Add(created);
        await storage.SetJsonAsync(ClassesKey, classes);
        return created;
    }

    public async Task<Classroom> JoinAsync(string joinCode)
    {
        if (!JoinCodes.IsWellFormed(joinCode)) throw new ClassroomException("Class codes are six letters and digits, like K7Q2MD.");
        if (auth.Current is not { } me) throw new ClassroomException("Sign in to join a class.");

        var code = JoinCodes.Normalize(joinCode);
        var target = (await ClassesAsync()).FirstOrDefault(c => c.JoinCode == code)
            ?? throw new ClassroomException("No class uses that code. Check it with your instructor.");

        var members = await MembershipsAsync();
        if (!members.Any(m => m.ClassId == target.Id && m.StudentId == me.UserId))
        {
            members.Add(new Membership(target.Id, me.UserId, me.DisplayName, DateTimeOffset.UtcNow));
            await storage.SetJsonAsync(MembersKey, members);
        }
        return WithCount(target, members);
    }

    public async Task RenameAsync(Guid classId, string name)
    {
        var classes = await ClassesAsync();
        foreach (var c in classes.Where(c => c.Id == classId && c.InstructorId == auth.Current?.UserId)) c.Name = name.Trim();
        await storage.SetJsonAsync(ClassesKey, classes);
    }

    public async Task RemoveMemberAsync(Guid classId, string studentId)
    {
        var members = await MembershipsAsync();
        members.RemoveAll(m => m.ClassId == classId && m.StudentId == studentId);
        await storage.SetJsonAsync(MembersKey, members);
    }

    public async Task LeaveAsync(Guid classId)
    {
        var members = await MembershipsAsync();
        members.RemoveAll(m => m.ClassId == classId && m.StudentId == auth.Current?.UserId);
        await storage.SetJsonAsync(MembersKey, members);
    }

    public async Task DeleteAsync(Guid classId)
    {
        var classes = await ClassesAsync();
        classes.RemoveAll(c => c.Id == classId && c.InstructorId == auth.Current?.UserId);
        await storage.SetJsonAsync(ClassesKey, classes);

        var members = await MembershipsAsync();
        members.RemoveAll(m => m.ClassId == classId);
        await storage.SetJsonAsync(MembersKey, members);
    }

    public async Task<IReadOnlyList<ClassMember>> MembersAsync(Guid classId) =>
        (await MembershipsAsync()).Where(m => m.ClassId == classId)
            .OrderBy(m => m.JoinedAt)
            .Select(m => new ClassMember(m.StudentId, m.StudentName, m.JoinedAt))
            .ToList();

    private async Task<List<Classroom>> ClassesAsync() => await storage.GetJsonAsync<List<Classroom>>(ClassesKey) ?? [];

    private async Task<List<Membership>> MembershipsAsync() => await storage.GetJsonAsync<List<Membership>>(MembersKey) ?? [];

    private static Classroom WithCount(Classroom c, List<Membership> members)
    {
        c.MemberCount = members.Count(m => m.ClassId == c.Id);
        return c;
    }
}
