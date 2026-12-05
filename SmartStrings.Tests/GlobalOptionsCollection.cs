namespace SmartStrings.Tests;

/// <summary>
/// Test classes that change the static SmartStrings options belong to this collection,
/// which does not run in parallel with any other test.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public class GlobalOptionsCollection
{
    public const string Name = "GlobalOptions";
}
