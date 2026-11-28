namespace Barotrauma.DSSIFactionCraft;

public sealed partial class Plugin : IBarotraumaPlugin
{
    private static readonly List<Action<IEventService>> unsubscribers = [];
    private static IEventService? eventService;

    internal static IEventService EventService => eventService ??= LuaCsSetup.Instance.EventService;

    internal static ILoggerService LoggerService => LuaCsSetup.Instance.Logger;

    internal static void Subscribe<T>(T subscriber) where T : class, IEvent<T>
    {
        EventService.Subscribe(subscriber);
        unsubscribers.Add(service => service.Unsubscribe(subscriber));
    }

    public void Init()
    {
        InitProjectSpecific();
        PluginServiceProvider.GetService<IItemComponentRegistrar>().RegisterAllItemComponents();
        PluginServiceProvider.GetService<IHarmonyProvider>().PatchAll();
    }

    partial void InitProjectSpecific();

    public void OnContentLoaded()
    {
    }

    public void Dispose()
    {
        if (eventService is { IsDisposed: false } service)
        {
            foreach (Action<IEventService> unsubscribe in unsubscribers)
            {
                unsubscribe(service);
            }
        }

        unsubscribers.Clear();
        eventService = null;
    }
}
