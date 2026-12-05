using ProfAlan.Domain.Automata;

namespace ProfAlan.Features.Automata.Models;

public sealed record RunRecord(string Input, ComputationResult Result);
