# Design.md — Shared Desktop Application Design System

## 1. Purpose and design principles

All applications should feel like members of one product family while retaining a visual identity appropriate to their purpose.

The default style is:

- clean, minimal, compact and functional;
- flat, colourful and restrained;
- clear typography and hierarchy;
- subtle borders and surfaces rather than heavy decoration;
- no unnecessary gradients, glow, excessive blur or generic “AI-looking” effects;
- consistent controls, spacing, iconography and interaction states.

Use supplied project branding and assets. Do not invent or replace logos without a reason.

## 2. Measurement rules

All dimensions below are **logical UI units / device-independent pixels (DIP)**, not physical screen pixels. Let the UI framework and operating system apply DPI scaling. Do not multiply these values manually for Windows display scaling.

These values are the shared baseline. A project may use a justified exception, but should document it in `Project.md` and keep related controls consistent.

## 3. Core dimensions

| Element | Baseline |
|---|---:|
| Main window minimum size | 640 × 420 DIP |
| Preferred initial window size | 1000 × 680 DIP |
| Compact utility initial size | 760 × 520 DIP |
| Title bar height | 40 DIP |
| Standard page horizontal padding | 20 DIP |
| Standard page vertical padding | 16 DIP |
| Compact page padding | 12 DIP |
| Standard section gap | 16 DIP |
| Compact element gap | 8 DIP |
| Small gap | 4 DIP |
| Large section gap | 24 DIP |
| Standard control height | 36 DIP |
| Compact control height | 30 DIP |
| Large primary action height | 40 DIP |
| Standard text field height | 36 DIP |
| Standard dropdown height | 36 DIP |
| Standard button minimum width | 80 DIP |
| Standard icon button | 32 × 32 DIP |
| Small icon button | 28 × 28 DIP |
| Standard icon size | 16 DIP |
| Large/feature icon size | 20–24 DIP |
| Standard card padding | 16 DIP |
| Compact card padding | 12 DIP |
| Standard card corner radius | 10 DIP |
| Standard control corner radius | 6 DIP |
| Small chip/badge corner radius | 4 DIP |
| Modal/dialog corner radius | 12 DIP |
| Standard border thickness | 1 DIP |
| Focus outline thickness | 2 DIP |

Do not force the preferred initial size if the application is intended to be a small utility. The window must remain usable at the minimum size or the project must document a justified larger minimum.

## 4. Title bar and window chrome

- Use a consistent title bar height of 40 DIP.
- Visually merge the title bar with the application surface; avoid a strong divider or unrelated title-bar colour.
- Align title-bar content vertically and use consistent left/right padding.
- Window controls are icon-only, without prominent filled backgrounds in the normal state.
- Use the shared semantic colours:
  - close: red;
  - maximize/restore: blue;
  - minimize: green.
- Use a 16 DIP glyph inside a 32 × 32 DIP interaction target where the platform/framework allows.
- Provide subtle hover, pressed, focus and disabled states. A hover surface is acceptable; avoid a permanent coloured button background.
- Preserve standard OS window behaviour, keyboard accessibility and platform conventions.
- Do not imitate Windows-specific chrome on Linux when doing so harms native usability.
- Do not hard-code physical pixel dimensions.

If tabs occupy the title-bar region, keep their height and alignment consistent with the title-bar system and avoid duplicate navigation.

### Custom window chrome (mandatory)

All applications must use a **custom-drawn/custom-styled title bar and window chrome** that belongs visually to the application. Do not use the generic, unmodified Windows or Linux title bar as the final product appearance.

- The title bar must visually flow into the main window surface: matching background/surface colour, borders, corner treatment and overall visual language.
- Avoid a visible seam or unrelated strip between the title bar and client area. The title bar and content should read as one coherent window.
- Keep the agreed 40 DIP baseline unless the application layout has an approved reason to differ.
- Implement window dragging, double-click maximise/restore, system menu where appropriate, minimise, maximise/restore and close behaviour.
- Preserve essential OS behaviours, keyboard accessibility, window snapping/resizing and platform conventions as far as the framework permits.
- On Windows and Linux, aim for the same product-owned visual design rather than falling back to each platform's generic title bar. Platform-specific implementation details may differ.
- Keep window control glyphs icon-only, aligned and visually integrated with the custom title bar. Their hit targets must remain comfortable.
- Do not imitate a different operating system's visual style. Customise the chrome to match the application itself.
- If a framework or window manager imposes a limitation, document it and explain the impact; do not silently ship a generic title bar as an equivalent solution.

## 5. Typography

Use the framework's reliable system font stack unless the project supplies and licenses a suitable font.

Baseline:

| Usage | Size |
|---|---:|
| Main page title | 22 DIP |
| Section heading | 16 DIP |
| Card/list heading | 14 DIP |
| Standard body/control text | 13 DIP |
| Secondary/help text | 12 DIP |
| Compact metadata | 11 DIP |

Use weight and spacing to establish hierarchy rather than excessive font sizes. Avoid truncating important labels. Allow text to wrap where needed and support OS text scaling.

## 6. Colours and themes

Every application must support:

- Light;
- Dark;
- System (follows OS preference).

Provide a persistent user setting for theme selection. Use shared semantic colour tokens rather than hard-coded per-view colours.

Required semantic roles include:

- application background;
- primary surface;
- elevated surface;
- primary text;
- secondary text;
- muted/disabled text;
- border/divider;
- accent;
- accent foreground;
- success;
- warning;
- error;
- focus.

Use sufficient contrast in both themes. Do not assume that a colour suitable for a light theme will work on dark surfaces. Apply theme resources consistently to windows, dialogs, menus, notifications and custom controls.

The project may define its accent colour and product identity in `Project.md`, but should retain the same semantic roles and contrast discipline.

## 7. Controls

### Buttons

- Standard height: 36 DIP.
- Primary action: 40 DIP where additional emphasis is useful.
- Corner radius: 6 DIP.
- Use clear primary, secondary, subtle/tertiary and destructive variants.
- Avoid multiple competing primary buttons in one visual group.
- Disabled state must be visibly distinct but remain readable.

### Text fields

- Standard height: 36 DIP.
- Corner radius: 6 DIP.
- Use consistent internal horizontal padding (10 DIP baseline).
- Labels, placeholders, validation messages and focus states must be visually consistent.
- Error text should be concise and placed near the affected field.
- Support keyboard focus, selection and accessible labels.

### Dropdowns and selectors

- Standard height: 36 DIP.
- Corner radius: 6 DIP.
- Match text fields in padding, border and focus treatment.
- Menus should use readable spacing and a clear selected/hover state.
- Avoid oversized menus that obscure the application unnecessarily.
- Each menu option's hover/selected surface must have a small, consistent horizontal inset from the menu's left and right edges.
- Give each option its own rounded corners; do not let the highlight touch the menu's outer edges or appear as a full-width square band.
- Keep the option inset and corner radius consistent across all items in the same menu.
- Ensure selected, hover and keyboard-focus states remain distinguishable without harsh fills.

### Cards and panels

- Standard corner radius: 10 DIP.
- Standard padding: 16 DIP; compact cards: 12 DIP.
- Use subtle surface contrast or a 1 DIP border. Avoid heavy shadows.
- Cards should group related information, not wrap every small control in a separate container.
- Hover, pressed, selected and focus feedback must respect the card's rounded shape.
- For clickable/selectable cards, prefer a subtle outline/border emphasis and a restrained, soft glow or shadow around the card perimeter.
- Do not show a square or rectangular overlay/background that ignores the card's corner radius. Do not apply a large opaque fill that makes the whole card flash or change shape.
- Keep the feedback restrained and consistent in Light and Dark themes. The card's geometry must not jump or resize between states.

### Tabs

- Use a consistent 36 DIP baseline for compact tabs unless title-bar integration requires a different arrangement.
- Clearly distinguish selected, hover and inactive states.
- Do not duplicate a tab's function in a second navigation system.

### Lists and tables

- Use consistent row heights and alignment within a view.
- Keep dense data readable; do not use oversized rows in compact utilities.
- Provide clear empty, loading, selected and error states.

### Sidebar

If an application uses a sidebar, it must always support a **full mode with both icons and text labels**. An icon-only collapsed mode may be offered as an additional option, but must not be the only available mode. Keep the expanded mode readable and avoid truncating essential labels.

- Sidebar navigation items must use the full available content width consistently.
- Hover, pressed, selected and focus backgrounds/indicators must have the same left and right bounds for every navigation item and align with the sidebar's content inset.
- Do not let the hover surface shrink to the text/icon width or vary according to label length.
- Keep a consistent small inset from the sidebar's outer edges; use the same inset for all items.
- Use the same corner radius and interaction geometry for every item in the same navigation group.

## 8. Navigation and responsive layout

- Do not add a sidebar unless it provides genuine value.
- Use tabs in a browser-like style when the application benefits from multiple persistent workspaces or documents.
- Avoid duplicate navigation and redundant controls.
- Keep layouts usable in compact windows and at common DPI scaling settings.
- Prefer flexible layout containers over fixed pixel positioning.
- Allow content to scroll rather than clipping controls.
- Keep primary actions easy to locate and secondary actions visually quieter.

## 9. Scrollbars

Use scrollbars only where content genuinely needs to scroll. Prefer layouts that fit their content and avoid introducing nested scroll regions without a clear usability reason.

When a scrollbar is necessary:

- Use a slim, visually quiet scrollbar in its idle state.
- Auto-hide or substantially fade the scrollbar when the user is not interacting with the scrollable region; it should become visible while scrolling and remain discoverable when the pointer is moved into the scrollbar area.
- When the pointer hovers over the scrollbar, smoothly expand its thickness so it is easier to grab and drag. Return it to the slim state when the pointer leaves and scrolling has settled.
- Preserve a sufficiently large interactive hit target even when the visible thumb/track is narrow, where the framework allows.
- The expanded hover state must not cause content layout to shift.
- Keep thumb, track, hover and pressed colours consistent with the active theme. Avoid permanently prominent, thick default OS scrollbars where a custom consistent treatment is feasible.
- Retain keyboard, touchpad, wheel and accessibility support. Do not hide the scrollbar in a way that makes scrolling undiscoverable or inaccessible.

## 10. Icons and imagery

- Prefer supplied project icons and assets.
- Use one consistent icon family and stroke/filled style within an application.
- Standard icon size is 16 DIP; use 20–24 DIP for prominent feature icons.
- Avoid mixing emoji, unrelated icon packs and inconsistent glyph weights in the main UI.
- Application icons should use the supplied project identity and correct platform formats.
- Images must scale without distortion and have appropriate fallback/empty states.

## 11. Common application areas

Unless a justified project-specific exception applies:

- Settings should provide language and theme selection where relevant.
- About/O programie should show application name, version and build information.
- Creator website, Facebook, Instagram and donation/support links may be shown as muted inactive placeholders until real URLs are supplied. Do not invent clickable destinations.
- Keep these common areas compact in small utilities.

## 12. Accessibility and interaction states

All interactive controls should provide:

- normal;
- hover;
- pressed;
- focused;
- disabled;
- selected/checked where applicable;
- validation/error where applicable.

Support keyboard navigation, visible focus, sensible contrast, meaningful accessible names and logical tab order. Do not rely on colour alone to communicate status.

## 13. Visual verification

For Avalonia applications, use Avalonia.Headless with Skia rendering to capture the real application UI. Capture relevant screens and states, including Light and Dark themes and compact layouts where appropriate.

Whenever UI appearance changes, provide fresh screenshots to the owner. During the initial visual-template stage, capture the main window, navigation, key controls and representative content before expanding into major functionality.

Headless screenshots do not verify native OS chrome, compositor effects, GPU rendering, actual DPI integration or real desktop input. Report these limitations and arrange real platform checks before RTM.

## 14. Project-specific exceptions

Document any deliberate deviation from this baseline in `Project.md`, including the reason and the exact affected views/controls. Do not let one-off exceptions create inconsistent styling elsewhere in the application.
