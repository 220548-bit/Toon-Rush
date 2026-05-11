/// <summary>
/// Implement on your results row prefab root (or a child). <see cref="ResultsUI"/> instantiates the prefab per <see cref="RaceResultEntry"/> and calls <see cref="Bind"/>.
/// </summary>
public interface IResultsRowView
{
    void Bind(RaceResultEntry entry);
}
