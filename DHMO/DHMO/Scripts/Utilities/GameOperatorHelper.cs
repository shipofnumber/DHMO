using System.Diagnostics.CodeAnalysis;

namespace DHMO.Utilities;

public static class GameOperatorHelper
{
    private const int MaxDepth = 1024;

    public static T? FindRegistered<T>(this IGameComponent? start) where T : class
    {
        object? current = start;
        var visited = new HashSet<object>();

        while (current != null && visited.Add(current))
        {
            if (visited.Count > MaxDepth) break;
            if (current is T matched) return matched;
            current = GetRegisteredParent(current);
        }
        return null;
    }

    public static bool TryFindRegistered<T>(this IGameComponent? start, [MaybeNullWhen(false)] out T result) where T : class
    {
        result = FindRegistered<T>(start);
        return result is not null;
    }

    private static ILifespan? GetRegisteredParent(object current)
    {
        switch (current)
        {
            case DependentLifespan dependent:
                return dependent.parentLifespan;

            case INestedLifespan:
                return ScanParentFromFields(current);

            case IGameOperator op when GameOperatorManager.Instance is { } manager:
                {
                    if (manager.operatorsDic.TryGetValue(op, out var lifespan))
                    {
                        return lifespan;
                    }
                    return null;
                }

            default:
                return null;
        }
    }

    private static ILifespan? ScanParentFromFields(object obj)
    {
        ILifespan? fallback = null;

        foreach (var field in obj.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (!typeof(ILifespan).IsAssignableFrom(field.FieldType)) continue;
            if (field.GetValue(obj) is not ILifespan candidate) continue;
            if (ReferenceEquals(candidate, obj)) continue;

            if (field.Name.Contains("parent", StringComparison.OrdinalIgnoreCase)) return candidate;
            fallback ??= candidate;
        }
        return fallback;
    }
}