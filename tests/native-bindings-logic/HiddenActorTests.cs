// An empty Taunt frame stayed on the board: a set-aside Taunt minion's hidden actor started its Taunt again (HiddenActorRules).
internal static class HiddenActorTests
{
    private static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception("hidden actor: " + name);
        Console.WriteLine("PASS hidden actor: " + name);
    }

    internal static void Run(string root)
    {
        Check(!HiddenActorRules.MayShowTaunt(false, true, false), "a hidden actor of a set-aside card shows no Taunt frame");
        Check(HiddenActorRules.MayShowTaunt(true, true, false), "a card still shown while it leaves keeps its frame");
        Check(HiddenActorRules.MayShowTaunt(false, true, true), "a minion entering the board starts its Taunt before it is shown");
        Check(HiddenActorRules.MayShowTaunt(false, false, false), "an actor without a card is left alone");

        string bridge = File.ReadAllText(Path.Combine(root, "plugin", "ClientBridge.cs"));
        Check(bridge.Contains("AccessTools.Method(typeof(Actor), \"ActivateTaunt\", Type.EmptyTypes)")
            && bridge.Contains("prefix: new HarmonyMethod(typeof(ClientBridge), nameof(SkipHiddenTaunt))"),
            "ClientBridge installs the prefix on Actor.ActivateTaunt");
        Check(bridge.Contains("private static bool SkipHiddenTaunt(bool ___m_shown, Card ___m_card) =>"), "the prefix reads the actor's own state");
    }
}
