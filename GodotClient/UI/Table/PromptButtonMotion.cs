using System;
using Godot;

namespace GodotClient.UI.Table;

/// <summary>
/// Aplica micro-animaciones táctiles (elevación al hover y rebote al presionar) a botones de prompts,
/// liberando señales y tweens automáticamente al salir del árbol.
/// </summary>
internal static class PromptButtonMotion
{
    public static void Attach(Button button, float hoverScale = 1.12f, float pressScale = 0.94f)
    {
        Tween? activeTween = null;
        var isHovered = false;

        void Animate(Vector2 targetScale, Color targetModulate, float duration, Tween.TransitionType trans)
        {
            if (!GodotObject.IsInstanceValid(button) || !button.IsInsideTree() || button.Disabled) return;
            button.PivotOffset = button.Size * 0.5f;
            activeTween?.Kill();
            activeTween = button.CreateTween().SetParallel().SetTrans(trans).SetEase(Tween.EaseType.Out);
            activeTween.TweenProperty(button, "scale", targetScale, duration);
            activeTween.TweenProperty(button, "modulate", targetModulate, duration);
        }

        void OnEntered()
        {
            isHovered = true;
            Animate(new Vector2(hoverScale, hoverScale), new Color(1.12f, 1.12f, 1.12f), 0.13f, Tween.TransitionType.Back);
        }

        void OnExited()
        {
            isHovered = false;
            Animate(Vector2.One, Colors.White, 0.14f, Tween.TransitionType.Cubic);
        }

        void OnDown() =>
            Animate(new Vector2(pressScale, pressScale), new Color(0.95f, 0.95f, 0.95f), 0.06f, Tween.TransitionType.Quad);

        void OnUp()
        {
            var scale = isHovered ? new Vector2(hoverScale, hoverScale) : Vector2.One;
            var tint = isHovered ? new Color(1.12f, 1.12f, 1.12f) : Colors.White;
            Animate(scale, tint, 0.11f, Tween.TransitionType.Back);
        }

        void OnExiting()
        {
            activeTween?.Kill();
            button.MouseEntered -= OnEntered;
            button.MouseExited -= OnExited;
            button.ButtonDown -= OnDown;
            button.ButtonUp -= OnUp;
            button.TreeExiting -= OnExiting;
        }

        button.MouseEntered += OnEntered;
        button.MouseExited += OnExited;
        button.ButtonDown += OnDown;
        button.ButtonUp += OnUp;
        button.TreeExiting += OnExiting;
    }
}
