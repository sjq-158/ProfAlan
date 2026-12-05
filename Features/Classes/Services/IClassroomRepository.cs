using ProfAlan.Features.Classes.Models;

namespace ProfAlan.Features.Classes.Services;

public interface IClassroomRepository
{
    Task<IReadOnlyList<Classroom>> MyClassesAsync();

    Task<Classroom> CreateAsync(string name);

    Task<Classroom> JoinAsync(string joinCode);

    Task RenameAsync(Guid classId, string name);
    Task LeaveAsync(Guid classId);
    Task RemoveMemberAsync(Guid classId, string studentId);
    Task DeleteAsync(Guid classId);
    Task<IReadOnlyList<ClassMember>> MembersAsync(Guid classId);
}
