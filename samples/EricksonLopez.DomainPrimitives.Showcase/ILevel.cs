// Copyright © Erickson Lopez. MIT License.
using System.Threading.Tasks;

namespace EricksonLopez.DomainPrimitives.Showcase;

/// <summary>
/// Represents an executable pedagogical level within the DomainPrimitives Showcase.
/// </summary>
public interface ILevel
{
    int LevelNumber { get; }
    string Title { get; }
    Task RunAsync();
}
