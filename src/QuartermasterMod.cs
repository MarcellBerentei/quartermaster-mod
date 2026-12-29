using Meitou.Game.Host.Input;
using Meitou.Modding;
using Meitou.Simulation;

namespace Quartermaster;

public sealed class QuartermasterMod : IMod
{
    public void Initialize(ModContext context)
    {
        context.RegisterCommand("quartermaster.restock", new RestockCodec());
        context.RegisterCommand("quartermaster.test", new TestCodec());
        context.RegisterCommand("quartermaster.uniform", new SetUniformCodec());
        context.AddSystem("quartermaster", _ => new QuartermasterSystem(context.Folder, context.LogError), SystemAnchor.End);
        var window = new QuartermasterWindow(context);
        context.MeitouUi.AddPanel("quartermaster", new MeitouPanelOptions("Quartermaster", 760, 560),
            (_, canvas, rect) => window.Draw(canvas, rect));
        context.MeitouUi.AddUtilityPill("quartermaster", 16, (_, canvas, rect) =>
        {
            bool open = context.Interface.IsWindowOpen("quartermaster");
            if (canvas.Button("quartermaster-pill", rect, "Quartermaster", selected: open, tooltip: "Squad loadouts and plot storage"))
                window.Toggle();
        });
        context.AddFrame(window.Frame);
        context.AddKeyAction("open", "Open Quartermaster", _ => window.Toggle(), Binding.Of(Key.Q));
    }
}
