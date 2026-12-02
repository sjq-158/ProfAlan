using ProfAlan.Features.Classes.Models;

namespace ProfAlan.Features.Classes.Services;

public interface IClassroomRepository
{
    /// <summary>Classes the current user teaches or has joined.</summary>
    Task<IReadOnlyList<Classroom>> MyClassesAsync();

    Task<Classroom> CreateAsync(string name);

    /// <summary>Joins the class with this code, or throws <see cref="ClassroomException"/> when no class uses it.</summary>
    Task<Classroom> JoinAsync(string joinCode);

    Task RenameAsync(Guid classId, string name);
    Task LeaveAsync(Guid classId);
    Task RemoveMemberAsync(Guid classId, string studentId);
    Task DeleteAsync(Guid classId);
    Task<IReadOnlyList<ClassMember>> MembersAsync(Guid classId);
}
