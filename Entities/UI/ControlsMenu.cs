using Fiourp;

namespace Unnamed
{
    public class ControlsMenu : SlidingMenu
    {
        protected override MenuNode Build()
            => new Column(
                new Label($"Add a control: {Input.UIAction1.GetAllControlNames(" or ")}", GameTheme.SmallTextSize),
                new Label($"Clear the controls: {Input.ButtonClear.GetAllControlNames(" or ")}", GameTheme.SmallTextSize),
                new ControlPicker("Jump", Player.JumpControls),
                new ControlPicker("Jetpack", Player.JetpackControls),
                new ControlPicker("Rope Swing", Player.SwingControls),
                new ControlPicker("Up", Player.UpControls),
                new ControlPicker("Down", Player.DownControls),
                new ControlPicker("Left", Player.LeftControls),
                new ControlPicker("Right", Player.RightControls),
                new Button("Back", UI.Back));

        public override void OnClose()
            => Platformer.SaveOptions();
    }
}
