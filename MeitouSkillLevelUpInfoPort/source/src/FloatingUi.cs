using Meitou.Game.Ui;
namespace Meitou.SkillLevelUpInfo;
// Floating controls are appended in the native damage-number pass, not hud.overlay.
internal sealed class FloatingUi(Display display) : IUiExtension
{
    public string Id => "sbdg.skilllevelupinfo.panel";
    public void Register(UiRegistration registration) => registration.AddCharacterPanelLines(display.Panel);
}

