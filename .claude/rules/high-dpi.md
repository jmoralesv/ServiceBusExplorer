---
paths:
  - "src/ServiceBusExplorer/**"
---

# High DPI rules

The app runs PerMonitorV2 on .NET Framework 4.8 with `AutoScaleMode.Dpi`. This decision is locked. Before changing DPI code, read "Root causes already found (do not rediscover)" in `high-dpi-status.md` in the notes folder (`E:\Repos\ServiceBusExplorer-notes\`).

## Configuration

- The DPI keys (`DpiAwareness`, `EnableWindowsFormsHighDpiAutoResizing`, `AnchorLayout.DisableHighDpiImprovements`) live in `<System.Windows.Forms.ApplicationConfigurationSection>` in `App.config`. WinForms silently ignores them in `appSettings`.
- `app.manifest` declares supported operating systems only. Don't add DPI settings to it.
- Never use `AutoScaleMode.Font`: it is not linear across DPI changes.

## Forms

- Every form derives from `DpiAwareForm`, never from `Form` or `ThemedForm` directly. `DpiAwareForm` derives from upstream's `ThemedForm`.
- Put DPI-dependent metrics (fonts set in code, item heights, splitter distances, hand-made layout) in an `OnDpiScaleChanged()` override. It runs once after the handle is created and on every DPI change.
- Don't set `AutoScaleDimensions` yourself during a DPI change. `DpiAwareForm.OnDpiChanged` synchronizes it with the old DPI before calling base, and any other order leaves padding and margins at the old DPI.
- Don't read a child control's `Handle` in a form's constructor. It creates the child in the parking window at the system DPI, and its font is then scaled twice.
- A child control that needs DPI metrics overrides its own `OnHandleCreated` (as `DashboardControl` does): child handles don't exist yet when the form's `OnHandleCreated` runs.
- Size a TreeView's rows with `ScaleTreeViewItemHeight`. Autoscaling never scales `ItemHeight`.

## DPI values

- Shared DPI math goes in `UIHelpers/DpiAwareHelper.cs`. Don't repeat it in forms or controls.
- The DPI of a window is `DpiAwareHelper.GetCurrentDpi(control)` (`GetDpiForWindow`). `Control.DeviceDpi` reports the system DPI until WinForms processes a DPI change, so it is wrong for a form created on a monitor with another DPI.
- Pixels scale from 96: `ScaleToCurrentDpi`. Font point sizes scale from the system DPI: `ScaleFontSizeForCurrentDpi`. These are different bases; don't mix them.
- Use `Font.GetHeight(dpi)`, not `Font.Height`, which uses the DPI captured when the font was created.

## Fonts

- `Control.Font` keeps its current object when the new font is equal to it. Disposing "the old font" after an assignment can therefore dispose the font still in use, and handle creation later fails with `Parameter is not valid`. Reuse the font when the size has not changed, cache one adjusted font per logical font, and dispose only fonts that no control uses.
- GDI+ `DrawString` sizes fonts with the system DPI. In owner-drawn code, convert the point size with `ScaleFontSizeForCurrentDpi` first.

## Menus

- Every context menu is a `DpiAwareContextMenuStrip`, never a plain `ContextMenuStrip`.
- Menu check marks depend on `DpiAwareHelper.AttachMenuCheckMarkScaling`. `DpiAwareForm` attaches it to the form's controls and their context menus. A context menu shown another way (for example, one that only lives in a `components` container) must be attached explicitly, as `MainForm` does.
- Leave menu item sizes, fonts, and images to WinForms' native ToolStrip layout. Custom menu sizing was tried and removed.

## Layout

- Prefer `TableLayoutPanel` and anchoring over layout code.
- Autoscaling does not scale the size of a control with `AutoSize`. Don't anchor an auto-sized panel to both sides; dock it, or use a `TableLayoutPanel`.
- WinForms does not scale margins inside a nested `UserControl` reliably across DPI changes. Keep them in 96-DPI units and restore them from the form's `OnDpiScaleChanged`.
- Don't rely on bottom or right anchors after setting `ClientSize` inside `OnDpiScaleChanged`; place those controls in the same method.
- Custom-painted controls (`HeaderPanel`, `Grouper`, `TabControlHelper`) compute their metrics at paint or layout time from the current DPI. Don't cache device pixels across DPI changes.

## Verification

- Compare against GA 6.3.1 at 100%. The 100% laptop is mandatory for every change, plus one 4K monitor: the previous attempt was reverted for a regression at 100%.
- Open every variant of a dialog, including optional parts that code shows later (the Delete dialog's deletion check was missed this way).
- Test launching on each monitor and moving in both directions. A form launched on a monitor whose DPI differs from the system DPI takes a different code path (the startup replay) from a form that is moved there.
- Before comparing fonts, check `logFontSize` and `treeViewFontSize` in the user's `UserSettings.config`. Larger values there are a setting, not a DPI bug.
- Also check the UI that is new since 2024: the Dashboard tab, the TreeView filter box, and the Event Grid screens.
- Keep probes and diagnostics outside the repository, and don't leave diagnostic logging in product code.
