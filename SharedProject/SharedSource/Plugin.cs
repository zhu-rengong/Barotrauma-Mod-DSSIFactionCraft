#if CLIENT
using DSSIFactionCraft.Gui;
#endif

namespace DSSIFactionCraft;

public sealed partial class Plugin : IBarotraumaPlugin
{
    private static readonly List<Action<IEventService>> unsubscribers = [];
    private static WeakReference<IEventService>? eventService;

    internal static IEventService EventService
    {
        get
        {
            IEventService service = LuaCsSetup.Instance.EventService;
            eventService = new(service);
            return service;
        }
    }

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
        IHarmonyProvider harmonyProvider = PluginServiceProvider.GetService<IHarmonyProvider>();
        harmonyProvider.PatchAll();
#if CLIENT
        TabMenuCrewListPatch.Apply(harmonyProvider);
#endif
    }

    partial void InitProjectSpecific();

    public void OnContentLoaded()
    {
    }

    public void Dispose()
    {
        if (eventService is not null
            && eventService.TryGetTarget(out IEventService? service)
            && service is { IsDisposed: false })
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
