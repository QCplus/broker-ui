using System.Reflection;
using System.Text.Json;
using BrokerUi.External;

namespace BrokerUi.Services;

/// <summary>
/// Discovers concrete classes inheriting BrokerMessage (External/) and provides a
/// JSON payload skeleton for each, computed from a default instance of the class.
/// </summary>
public sealed class MessageTypeCatalog
{
    private static readonly JsonSerializerOptions SkeletonOptions = new()
    {
        WriteIndented = true,
    };

    public MessageTypeCatalog()
    {
        var skeletons = new SortedDictionary<string, string>(StringComparer.Ordinal);

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = [.. ex.Types.Where(t => t is not null)];
            }

            foreach (var type in types)
            {
                if (!type.IsSubclassOf(typeof(BrokerMessage)) || type.IsAbstract)
                {
                    continue;
                }

                var instance = Activator.CreateInstance(type);
                skeletons[type.Name] = JsonSerializer.Serialize(instance, SkeletonOptions);
            }
        }

        Names = [.. skeletons.Keys];
        Skeletons = skeletons;
    }

    /// <summary>Concrete subclass names, alphabetically.</summary>
    public IReadOnlyList<string> Names { get; }

    /// <summary>Class name → indented camelCase JSON skeleton of a default instance.</summary>
    public IReadOnlyDictionary<string, string> Skeletons { get; }
}
