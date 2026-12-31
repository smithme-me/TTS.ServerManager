# Theming

| File | Holds |
|---|---|
| `App.axaml` | The order of the resources and styles, and the converters |
| `Themes/Colors.axaml` | The brushes, for the light and the dark theme |
| `Themes/Icons.axaml` | The icons, as path data |
| `Themes/ScrollBars.axaml` | Scroll bars as in Windows 11 |
| `Themes/Controls.axaml` | Text, buttons, cards, badges, flyouts, tabs |
| `Themes/Tables.axaml` | The table header, its splitters and its rows |
| `Themes/Windows.axaml` | The window, the title bar and the caption buttons |
| `AppTheming.cs` | Applies the theme, accent color and transparency settings |
| `Views/WindowTheming.cs` | The blur and the tint of a window |

## Colors

- Use `{DynamicResource ...}` for a brush, so that it follows a change of the theme.
- A new brush goes into both theme dictionaries in `Colors.axaml`.
- For the accent color, use `AccentTextBrush` for text and icons, and the class `primary` for a button.

## The accent color

Fluent reads the OS accent color as `SystemAccentColor` and 6 shades of it. A custom color writes these 7 keys to the
application resources, which come before the theme's. To go back, `AppTheming.SetAccent(app, null)` removes them
(`ThemingTests`).

## The transparent window

A window with the class `chrome` calls `WindowTheming.Apply(this)` in its constructor.

| OS setting | Window |
|---|---|
| Transparency effects on, with blur | The blurred desktop under the theme tint; the setting gives the see-through share |
| Transparency effects on, no blur | Almost solid, because a sharp desktop behind text is hard to read |
| Transparency effects off | The class `solid`: the theme background |

`WindowTheming` checks the OS setting again when a window becomes active. Each card on the window is a half-transparent
brush, such as `ListCardBackgroundBrush`, so the tint shows through it.

## The title bar

The content extends into the title bar. Avalonia draws the caption buttons in the right 139 px of it. `MainWindow.axaml`
keeps this space free, and the rest of the bar moves the window. Set `IsHitTestVisible="False"` on text in the bar.

- `Button.caption`: a button beside the caption buttons, 45 x 30 px, with a `PathIcon`.

## Buttons

| Class | Use |
|---|---|
| `primary` | The one main action of a dialog |
| `dialog` | The other buttons of a dialog |
| `toolbar`, `toolbar small` | An icon, with a tooltip that says what it does |
| `toolbar active` | An icon button whose filter is on |
| `link` | Text that opens another page |

## The app icon

The icon is in 3 places: `Assets/app-icon.ico` (16 to 256 px) for the window and the tray, its source `Assets/app-logo.svg`, and
the lines `LogoLines` in `Icons.axaml` with `LogoBrush` in `Colors.axaml` for the title bar. Change them together.
