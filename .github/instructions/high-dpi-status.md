# High DPI Work — Status Summary (2026-12-26)

Detailed status of the fork's work on paolosalvatori/ServiceBusExplorer#440. Start with `.github/HANDOVER.md` (current state, tools, and next steps).
Read this together with `.github/copilot-instructions.md` (project/fork overview, monitor test matrix).

## Decision (LOCKED): PerMonitorV2

- Chosen over `system` awareness after 10 test rounds on the shared monitor matrix (4K@150%, 4K@100%, FullHD@100%).
- `system` awareness renders at the *system* DPI (primary monitor's scale at logon) and Windows bitmap-scales the window on every other monitor → that softness is the blur behind revert #807, reproduced with log evidence (`DeviceDpi=144` reported on a 96-DPI FullHD monitor).
- PMv2 renders natively per monitor and is migration-forward (.NET 6+ invests in PMv2; note modern .NET still defaults to `SystemAware`, semantically the same as net472 `system`).
- The app and tests now target .NET Framework 4.8 (`net48`); shared .NET Framework libraries remain on `net472`.
- PerMonitorV2 and `EnableWindowsFormsHighDpiAutoResizing` are configured in `App.config`. The manifest declares supported operating systems only: Windows 10 and 11 (user decision, 2026-12-26; see "Scope decisions (user, 2026-12-26)").
- Custom-painted controls and application-specific layout still need DPI-change handling; .NET Framework 4.8's native ToolStrip DPI support does not resolve the remaining font and layout issues, and it has two menu gaps of its own (root causes 16 and 17, both worked around in PR1).
- **Required pairing**: `AutoScaleMode.Dpi` with `AutoScaleDimensions = 96F, 96F` (flipped globally, commit `8122382`) + `EnableWindowsFormsHighDpiAutoResizing=true`. Both DPI settings must live in `<System.Windows.Forms.ApplicationConfigurationSection>` in App.config — WinForms **silently ignores them in `appSettings`** (the same ineffective placement PR #797 had). `AutoScaleMode.Font` is non-linear across DPI changes — do not use.

## Layer plan (9 stacked layers → sequential upstream PRs, one at a time)

| Layer | Content | Old-branch commits (high-dpi-commits) |
|---|---|---|
| 440-1-foundation | PMv2 manifest/config, DpiAwareForm (startup DPI replay), MainForm/ConnectForm/dialogs, HeaderPanel, Grouper arc, TreeView ItemHeight, owner-drawn tab label font | 1–8, 37–38, d18235a (adapted) |
| 440-2-handle-controls | Handle* controls + TimeSpanControl + list view headers + the Event Grid screens (four forms and three `HandleEventGrid*Control`s; user decision, 2026-12-26; no 2024 commits exist for them) | 9–18 |
| 440-3-helpers | ListViewHelper, AuthorizationRulesDataGridViewHelper, TreeView check, TextForm | 19–24 |
| 440-4-tab-control | TabControlHelper + tab header fixes (6bfe318 touches only OptionForm.Designer.cs). The label font fix "Draw owner-drawn tab labels at the monitor's DPI" is already in PR1 because the Options dialog is part of PR1's gate (user decision, 2026-12-25) | 26–29 |
| 440-5-grouper-splitter | Grouper CustomPaint + SplitterDistance + MessageForm | 30–33 |
| 440-6-list-treeview | CheckBoxList spacing + remaining TreeView ItemHeight | 34–35 |
| 440-7-test-topic | TestTopicControl TableLayoutPanels + chart + listview | 39–46 |
| 440-8-test-queue | TestQueueControl ports + TableLayoutPanels | 47, 50–52 |
| 440-9-listener | ListenerControl + ContainerForm listener windows | 48–49 |

Do NOT blind cherry-pick: the 2024 base is far behind current `main` (Dashboard tab, TreeView filter box, and the entire Event Grid feature are new since 2024 and have zero High DPI coverage — test them on every layer). Merge commits 25/33/36 are dropped.

## Designer baselines other than 96 DPI (visual-test watchlist)

Most forms and controls store 96-DPI layouts (`AutoScaleDimensions = 96F, 96F`). The Event Grid designers below store 150% layouts (`144F, 144F`), so WinForms scales them by `runtime DPI ÷ 144`. Changing only their baseline to 96 would make them 1.5× too large; normalizing them requires converting their stored sizes, locations, margins, and paddings as well.

PR1 moves 46 designers from `AutoScaleMode.Font` to `Dpi` and keeps each file's design DPI: 42 go from `6F, 13F` (100%) to `96F, 96F`, and four go from `9F, 20F` (150%) to `144F, 144F`. The commit "Enable PerMonitorV2 DPI awareness on .NET Framework 4.8" switches `MainForm` and `ContainerForm`; "Switch all forms and controls to AutoScaleMode.Dpi" switches the other 44. Commits are cited by title because their hashes change on every rebase and when PR1's commits are consolidated.

| Designer file (`src/ServiceBusExplorer/`) | Origin of the 144-DPI baseline |
|---|---|
| `Controls/HandleEventGridNamespaceControl.Designer.cs` | "Switch all forms and controls to AutoScaleMode.Dpi" converted `AutoScaleMode.Font` (9×20, authored at 150%) to `Dpi` with 144×144 |
| `Controls/HandleEventGridTopicControl.Designer.cs` | Same conversion |
| `Controls/HandleEventGridSubscriptionControl.Designer.cs` | Same conversion |
| `Forms/PublishEventForm.Designer.cs` | Same conversion |
| `Forms/CreateEventGridTopicForm.Designer.cs` | Already `Dpi` with 144×144 upstream; PR1 does not change this designer |
| `Forms/CreateEventGridSubscriptionForm.Designer.cs` | Already `Dpi` with 144×144 upstream; PR1 does not change this designer |

**Testing scope:** PR1 changes these designer files now, but their visual testing belongs to the future layers or steps that address each screen; PR1 does not claim them as verified. The same applies to the other designers PR1 switches. In their own files, the 21 user controls get only this switch (shared controls such as Grouper and HeaderPanel still change in PR1); the 25 forms also start deriving from `DpiAwareForm` (see "Forms moved to DpiAwareForm in PR1"). PR1's own visual gate covers the main window (menus, TreeView filter box, Dashboard) and the Connect and Event Grid Connect dialogs.

None of the six designers above has had a dedicated visual pass. The Event Grid screens are assigned to layer 440-2 (user decision, 2026-12-26). When they are addressed, compare each one side by side with GA at 100% and 150%, both launched on and moved to each monitor. Then decide whether to keep the 144-DPI baseline or normalize the designer to 96 DPI together with all its stored metrics.

Related exceptions: `HandleRuleControl` intentionally stays at `AutoScaleMode.None` (layer 440-2), and `EventGridConnectForm`'s settings Grouper uses `AutoScaleMode.None` because the dialog restores its logical layout manually.

## Forms moved to DpiAwareForm in PR1

PR1 changes the base class of all forms to `DpiAwareForm` (28 before the upstream sync on 2026-12-26; 30 after it, with upstream's new `BodyFilterForm` and `EventHubArmForm`, and `DpiAwareForm` itself now derives from upstream's `ThemedForm`). Originally: all 28 forms from `Form` to `DpiAwareForm`, which gives each of them the startup DPI correction and the monitor-change handling. This is a behavior change on top of the designer switch: 25 of these forms also get the switch above, and three (`CreateEventGridTopicForm`, `CreateEventGridSubscriptionForm`, `ReceiveEventForm`) already used `Dpi` in their designers.

| Forms | PR1 change | Visual status |
|---|---|---|
| `MainForm`, `ConnectForm`, `EventGridConnectForm` | Base class, designer switch, and layout rework | Verified at 100% and 150%, launched on and moved between monitors; probe-checked again on 2026-12-25 |
| `ChangeStatusForm`, `ClipboardForm`, `DeleteForm`, `NewVersionAvailableForm`, `ParameterForm`, `SelectEntityForm` | Base class, designer switch, and PR1 layout code | Probe-checked on 2026-12-25 at 100% and 150%, launched on each monitor, moved, and returned, against GA 6.3.1 (see "Probe review (2026-12-25)"). The remaining differences are cosmetic. The user's human check passed on 2026-12-26; it found the deletion check bug in `DeleteForm`, fixed the same day (see "Delete dialog deletion check (2026-12-26)") |
| The other 19: `AboutForm`, `ChangeQueueStatusForm`, `CollectionEditorForm`, `ContainerForm`, `CreateEventGridSubscriptionForm`, `CreateEventGridTopicForm`, `DateTimeForm`, `DateTimeRangeForm`, `EventDataForm`, `FilterForm`, `MessageForm`, `OptionForm`, `PublishEventForm`, `ReceiveEventForm`, `ReceiveModeForm`, `RegistrationForm`, `RegistrationsForm`, `TextForm`, `UploadCertificateForm` | Base class only, plus the designer switch for the 16 whose designers used `Font` (`FilterForm` also drops two unused `using` directives) | Probe-checked on 2026-12-25: `AboutForm`, `ChangeQueueStatusForm`, `DateTimeRangeForm`, `FilterForm`, `OptionForm`, `ReceiveModeForm`, `TextForm`. Not checked: the other 12; state this in the PR description. Their detailed testing belongs to later layers |

## Human check of the six PR1 dialogs (done on 2026-12-26)

The 2026-12-25 probe review measured these six dialogs on both monitors; this check is the user's visual confirmation, about 10 minutes. Start the Release build (`src\ServiceBusExplorer\bin\Release\ServiceBusExplorer.exe`) on the 100% laptop and connect to a namespace that has a queue. Open each dialog below, then move the main window to the 150% monitor and open each one again. With one dialog open on each monitor, also drag it to the other monitor and back. Look for cut or overlapping text, misplaced buttons, blurry text, and the initial focus, and compare with GA 6.3.1 (`C:\ProgramData\chocolatey\lib\servicebusexplorer\tools\ServiceBusExplorer.exe`) at 100%. Close every dialog with **Cancel**: OK in the Change Status dialog changes the queue's status, and OK in the Warning dialogs deletes entities.

| Dialog (title) | How to open it |
|---|---|
| `ChangeStatusForm` ("Change Status") | Right-click a queue, then Set Status, then a status that is not checked, such as Disabled. |
| `ClipboardForm` ("URL") | Right-click a queue, then Copy Queue URL. |
| `DeleteForm` ("Warning"), entity variant | Right-click a queue, then Delete Queue. |
| `DeleteForm` ("Warning"), message variant | Right-click the Queues node, then Delete Queues. |
| `NewVersionAvailableForm` ("Version Checker") | Click the "New Version … is available" link at the top right of the main window; development builds show it because their version is lower than the latest release. Close the dialog. |
| `ParameterForm`, rename variant | Right-click a queue, then Rename Queue. The user checked it at 100% on 2026-12-25 (the cursor is in the name box). |
| `ParameterForm`, IoT Hub variant | Actions, then Create IoT Hub Listener (no connection needed). |
| `SelectEntityForm` | Select a queue in the tree, then click "..." next to "Forward To:" in its properties. The properties panel behind it belongs to layer 440-2. |

The probe already measured these differences from GA; they are cosmetic and need no report: `ParameterForm`'s controls sit 5px further left, `ChangeStatusForm` is 13px wider, `DeleteForm`'s label sits 4px further left and its message variant is 3px narrower, `NewVersionAvailableForm`'s labels sit 10–12px higher, and window sizes after a move can be 1–2px off.

## 440-1-foundation — current branch

Since 2026-12-26 the branch is `fork-tooling` plus eight consolidated product commits on the current upstream `main` (see "Upstream sync and consolidation (2026-12-26)"); the rest of this paragraph describes the 50 commits they replace. The branch is based on `fork-tooling` and contains product changes only; all fork documentation lives on `fork-tooling`. Its initial commit enables PerMonitorV2 with `AutoScaleMode.Dpi` and targets .NET Framework 4.8. Later commits restore native ToolStrip dropdown layout, fix the Event Grid Connect dialog, move the DPI helpers to `DpiAwareHelper`, apply the fixes from the 2026-12-25 probe review (see "Probe review (2026-12-25)"), add the menu check mark workaround (see "View menu check mark (2026-12-26)") and the context menu DPI fix (see "Context menu DPI (2026-12-26)"), and end with two follow-up fixes for them (see "Menu follow-ups (2026-12-26)"). The branch history contains the preceding DPI and layout iterations; consolidate them when creating `pr/440-1-foundation`.

## DpiAwareForm mechanism (`src/ServiceBusExplorer/Forms/DpiAwareForm.cs`)

- `OnHandleCreated` (once per form): attaches the menu check mark workaround to the form's menus (`DpiAwareHelper.AttachMenuCheckMarkScaling(this)`, root cause 16), then `windowDpi = DpiAwareHelper.GetCurrentDpi(this)` (`GetDpiForWindow`). WinForms starts every form at the system DPI, and Windows sends no `WM_DPICHANGED` when it creates a window on a monitor with another DPI. When `windowDpi != DeviceDpi`, `ReplayDpiChange(windowDpi)`:
  - restores the layout's client size with frame sizes from `AdjustWindowRectExForDpi`, resizing through `SetWindowPos` because the `Size` setter would mark the form for the next autoscale pass;
  - scales fonts set on child controls (`ScaleLocalFonts`); a control whose handle already exists gets only the remaining factor (root cause 9);
  - sends a synthetic `WM_DPICHANGED`, so WinForms rescales the form, updates `DeviceDpi`, and calls `OnDpiChanged`. Later monitor moves take the regular path;
  - holds back an activating `WM_ACTIVATE` while the replay runs and passes it to WinForms after `SetVisibleCore(true)` shows the form (root cause 14).

  When the DPIs already match: `OnDpiScaleChanged()` + `PerformLayout()` + `SynchronizeDpiAutoScaleDimensions(DeviceDpi)` + `Invalidate(true)`.
- `OnDpiChanged`: `SynchronizeDpiAutoScaleDimensions(e.DeviceDpiOld)` **before** `base.OnDpiChanged` (root cause 10), then base, then restore the scaled `MinimumSize` (base replaces it with the new window size when the DPI decreases), `OnDpiScaleChanged()`, `PerformLayout()`, synchronize with the new DPI, and `Invalidate(true)`.
- `OnDpiScaleChanged()`: virtual hook for DPI-dependent metrics; runs once after handle creation and on every DPI change. MainForm's override sets the initial splitter distances once, applies DPI-adjusted fonts (TreeView, log, main tabs, new-version link, filter clear button, header panels), recomputes the TreeView item height, updates the Dashboard metrics, and lays out the main split container. ConnectForm and EventGridConnectForm restore their logical layouts there.
- Child-handle timing: at the form's `OnHandleCreated`, child handles don't exist yet → child controls needing DPI metrics (DashboardControl) override their own `OnHandleCreated`.
- Shared helpers live in `UIHelpers/DpiAwareHelper.cs` (internal static), moved there by "Move DPI helpers from DpiAwareForm to DpiAwareHelper": `SystemDpi`, `GetCurrentDpi(Control)` (window DPI from `GetDpiForWindow`, falling back to the system DPI before the handle exists), `ScaleToCurrentDpi`, `ScaleBetweenDpi`, `ScaleFontSizeForCurrentDpi`, and `ScaleBitmapToCurrentDpi`. `AttachMenuCheckMarkScaling(Control)` was added there later for root cause 16, and `GetMonitorDpi(Rectangle)` (the DPI of the monitor under a rectangle, from `MonitorFromRect` and `GetDpiForMonitor`) for root cause 17. The P/Invokes are in `UIHelpers/NativeMethods.cs`; `GetDpiForWindow` requires Windows 10 1607 or later, and `GetDpiForMonitor` Windows 8.1 or later (see "Open: Windows 7 and 8.1 compatibility"). `DpiAwareForm` keeps the protected `ScaleTreeViewItemHeight(TreeView)` and `SynchronizeDpiAutoScaleDimensions(int)`.

## Root causes already found (do not rediscover)

1. **Original net472 startup DPI leak**: In the original net472 tests, `Control.DeviceDpi`/`LogicalToDeviceUnits` reported **system DPI** (fixed at logon) at handle creation even when the window was created on a different-DPI monitor; the framework initial autoscale also used system DPI, and no `DpiChanged` fired. `GetDpiForWindow(Handle)` is the OS truth. Revalidated on .NET Framework 4.8 on 2026-12-25: a dialog created on the 96-DPI monitor still reports `DeviceDpi=144` at `HandleCreated`, and Windows sends no `WM_DPICHANGED` (see root cause 8).
2. **components.Components gotcha**: only controls constructed with the `IContainer` overload (e.g. `new ContextMenuStrip(this.components)`) are reachable via `components.Components`; `mainMenuStrip`/`statusStrip` are `new XxxStrip()` (MainForm.Designer.cs:57) and were missed by the ImageScalingSize loop → normalize them explicitly (`8920e77`).
3. **TreeView ItemHeight**: WinForms form autoscale NEVER scales `ItemHeight` (custom property). GA 6.3.1 (chocolatey) has **no DPI declaration at all** → DPI-unaware → designer `ItemHeight=20` fixed forever (MainForm.Designer.cs:716, SelectEntityForm.Designer.cs:177). Font-only heights (old `d18235a`) cram the 16px node icons (Round 10 tiny-tree regression: 13px rows). Current formula in `ScaleTreeViewItemHeight`: `Max(ceil(Font.GetHeight(currentDpi)), ScaleToCurrentDpi(20))` → 20px@100%, 30px@150% — identical physical inches (30/144 = 20/96), which is what PMv2 is for. `Font.GetHeight(dpi)` is exact; `Font.Height` uses the DPI captured when the Font was created.
4. **Font settings confounder**: the test machine's `UserSettings.config` had `logFontSize=12`/`treeViewFontSize=12` (written months before testing) → dev looked "bigger than GA". Keys removed; defaults are 8.25 (MainSettings.cs:100-101), applied via TwoFilesConfiguration.GetDecimalValue fallback when keys are absent.
5. **comctl32 TreeView quirk under PMv2**: `TVM_GETITEMHEIGHT` readbacks are scaled/mangled (logs showed 13/9/6 for the same set value) — cosmetic in logs, don't trust the readback.
6. **Not ours**: Dashboard grid's 9pt Segoe fonts + "Sync with treeview" toolbar overlap come from upstream #866 (Apr 2026), not from 440-1 changes.
7. **Stale-system-DPI scenarios**: changing a monitor's scale without sign-out leaves systemDpi at the logon value; the startup correction (GetDpiForWindow probe) handles the launch case.
8. **Startup DPI replay**: .NET Framework 4.8 starts every form at the system DPI, and Windows sends no `WM_DPICHANGED` for a window created on a monitor with another DPI. The earlier `Scale(windowDpi/systemDpi)` correction fixed the bounds but left `Form.DeviceDpi`, the form font, and fonts set on child controls at the system DPI, so later moves needed a corrective factor. `DpiAwareForm` now replays the missed `WM_DPICHANGED` (commit "Replay the missed DPI change for forms opened on another monitor"). WinForms sizes the window with the system-DPI frame, so the replay restores the client size first, through `SetWindowPos`; setting `Size` instead flagged the next autoscale pass and opened MainForm at two thirds of its size.
9. **Parked handles**: reading a child's `Handle` before the form has one creates the child in WinForms' parking window at the system DPI. MainForm's constructor does this for `filterTreeViewTextBox` (`EM_SETCUEBANNER`). Reparenting it sends `WM_DPICHANGED_BEFOREPARENT`, which rescales its local font again, so the filter box showed 3.67pt instead of 5.5pt on a 100% monitor. The replay gives such a control only the factor `child.DeviceDpi / layoutDpi`.
10. **AutoScaleDimensions invariant**: `CurrentAutoScaleDimensions` stays cached at the old DPI until `Form.OnDpiChanged` rescales the form. Setting `AutoScaleDimensions` to the new DPI before base runs an autoscale pass with the inverse factor on every explicitly sized control, and their padding and margins then stay at the old DPI. On the Dashboard toolbar, spacing kept the 150% values after a move to 100% and grew by half on the way back; this came from "Use a single DPI scaling owner for main windows". Always synchronize with the **old** DPI before base ("Keep autoscaling neutral until WinForms rescales the form", which also removed `HandlesDpiScaleManually`).
11. **Disposed fonts**: `Control.Font` keeps its current font object when the new font is equal, so disposing every replaced DPI-adjusted font left controls holding disposed fonts, and ComboBox handle creation failed with `Parameter is not valid` when MainForm started on a monitor whose DPI differs from the system DPI. Cache one adjusted font per logical font and dispose only fonts no longer in use ("Keep Dashboard DPI fonts alive while controls use them"; the Event Grid Connect dialog had the same bug).
12. **Anchor layout**: with `DpiAwareness` set, .NET Framework 4.8's improved anchor layout keeps the old anchor distances when a child's right or bottom edge falls outside the container's `DisplayRectangle`. Grouper children always extend into its 20px padding, so trees, text boxes, and date pickers in SelectEntityForm, DateTimeRangeForm, FilterForm, ReceiveModeForm, and TextForm got negative x positions and oversized widths at every scale, including 100%. App.config sets `AnchorLayout.DisableHighDpiImprovements=true` ("Disable the WinForms anchor layout high DPI improvements").
13. **Owner-drawn tab labels**: GDI+ `DrawString` sizes fonts with the system DPI, so `TabControlHelper`'s fixed 8.25pt labels were drawn 1.5 times too large and clipped on a 100% monitor next to a 150% primary, and broke "Receiving" onto a hidden second line at 150%. The label font is converted with `ScaleFontSizeForCurrentDpi`, drawn with `NoWrap`/`NoClip`, and disposed after each paint ("Draw owner-drawn tab labels at the monitor's DPI"). The upstream `Handle*`/`Test*`/`Listener` designers set an 8.75pt font on their TabControls (6bfe318 applied the same idea to OptionForm), so the helper keeps its own 8.25pt label font instead of drawing with `e.Font`, which would change the labels at a single DPI.
14. **Early activation during the replay**: `Form.OnDpiChanged` sets `MinimumSize` to the suggested size when the DPI decreases, and the `MinimumSize` setter calls `SetWindowPos` with `SWP_NOZORDER` only, which activates the still hidden form (decompiled `Form.cs`: the setter passes flag 4, while the `SetWindowPos` call in `OnDpiChanged` passes 20, which includes `SWP_NOACTIVATE`). `DpiAwareForm`'s own `MinimumSize` restore does the same when the DPI increases on a form with a designer `MinimumSize` (only ReceiveEventForm has one). WinForms then raised `Activated` and picked the initial focus before any child control existed, and showing the form did not activate it again. Every probed dialog opened on a 100% monitor next to a 150% primary had no focused control, including Rename, Connect, and Options; the `Activated` focus handlers of TextForm and FilterForm ran too early to have an effect. Only Event Grid Connect, which focuses Subscription ID in `OnShown`, kept its focus. Adding `SWP_NOACTIVATE` in `WM_WINDOWPOSCHANGING` does not prevent the activation (tested). The fix holds back the `WM_ACTIVATE` and passes it on after `SetVisibleCore(true)` ("Give forms opened on another monitor their initial focus").
15. **Probe artifact, not an app bug**: AboutForm's 40 ms animation timer starves `Application.DoEvents` when a paint at 150% takes longer than 40 ms, so the probe's 45-second guard closes it.
16. **Menu check mark cache**: .NET Framework 4.8's `ToolStripMenuItem` keeps its check mark images in two private static fields, `checkedImage` and `indeterminateCheckedImage` (decompiled `ToolStripMenuItem.cs:97-100`). The first item that needs one creates it at that item's check size (`ToolStripMenuItem.cs:234-238`). That already happens while the form is constructed, before any window exists, so the size comes from the system DPI (`ToolStripMenuItem.cs:654`; probe: `MENU constructed static ToolStripMenuItem.checkedImage=24x24`). The `DeviceDpi` setter updates the item's check size but never clears the cache (`ToolStripMenuItem.cs:462-473`). A dropdown sizes its rows from the cached image (`ToolStripDropDownMenu.cs:406-410, 419`), and the renderer copies the image 1:1 into the item's image rectangle, which has the dropdown's `ImageScalingSize` (`ToolStripMenuItemInternalLayout.cs:82-84`, `ToolStripRenderer.cs:884`). On the 100% laptop next to the 150% primary, the View menu rows were 30px tall instead of GA's 22px, and only the top-left 16×16 pixels of the 24×24 Log Window check were drawn. A plain WinForms form without app code showed the same. On a monitor above the system DPI, the check would be too small instead. .NET 10 clears the cache in the `DeviceDpi` setter. The workaround, `DpiAwareHelper.AttachMenuCheckMarkScaling` ("Scale menu check marks to each dropdown's DPI"), handles every dropdown's `Opening` event: when the cached image's size differs from `dropDown.LogicalToDeviceUnits(16×16)`, it clears both fields. Then, if the dropdown has a checked or indeterminate item, it lays the dropdown out from scratch on every opening (`SuspendLayout`, `ResumeLayout(false)`, `PerformLayout`; "Lay out checked menus again every time they open"), because `PerformLayout` alone keeps the preferred size cached with the old image, and a dropdown can have been laid out with an image of another size even when the current image matches (see "Menu follow-ups (2026-12-26)"). `DpiAwareForm` attaches it to each form's controls and their `ContextMenuStrip`s, and MainForm also attaches it to the context menus in its `components` container, which tree nodes show. All dropdowns share the images on .NET 10 too, so test the menus on both monitors before removing the workaround after a migration to .NET 10.
17. **Context menus keep their first DPI**: .NET Framework 4.8 reads the DPI of a control that is not a Form only in `Control.OnHandleCreated` (`deviceDpi = GetDpiForWindow(...)`, then `RescaleConstantsForDpi`; decompiled `Control.cs:11606-11613`), and only `Form.WndProc` handles `WM_DPICHANGED` (`Form.cs:6558-6561`). A `ContextMenuStrip` is a top-level window but not a Form, so it keeps the DPI of the monitor where its window was created. Menu bar dropdowns are not affected because they follow their MenuStrip's DPI (`ToolStripDropDownItem.ToolStrip_RescaleConstants`). The probe opened the queue context menu on the 100% laptop, moved MainForm, and opened it on the 150% monitor: `contextMenu deviceDpi=96 windowDpi=144`, so it was drawn at two thirds of its size. In the reverse order, it was drawn 1.5 times too large on the laptop (`deviceDpi=144 windowDpi=96`). .NET 10 handles it in `ContextMenuStrip.SetVisibleCore` (dotnet/winforms `release/10.0`, `ContextMenuStrip.cs:123-140`): once the menu is visible, it calls `RecreateHandle()` when `DeviceDpi != GetDpiForWindow(this)`, and the new handle reads the DPI again. It waits until the menu is visible because a hidden menu's window is owned by WinForms' parking window and can report the primary monitor's DPI (probe: while hidden, the menu's window reported 144 in every run, also after the menu had been shown on the 100% laptop). .NET Framework 4.8 has the same `ToolStripDropDown.RecreateHandleCore` (`ToolStripDropDown.cs:1886-1897`). The first fix ("Rescale context menus to the DPI of the monitor where they are shown") copied that check and had two problems (see "Menu follow-ups (2026-12-26)"): a window recreated while the menu is visible has no drop shadow and is not topmost, and the visible window's DPI is not reliable either when the main window spans two monitors. The current fix, `Controls/DpiAwareContextMenuStrip.cs` ("Rescale context menus before they are shown"), compares the menu's DPI with the DPI of the monitor under the menu (`DpiAwareHelper.GetMonitorDpi(Bounds)`) before a hidden menu is shown, and recreates the hidden window when they differ. All 42 context menus use it: 41 in designers and the one `DashboardControl` creates. New context menus must use it too; the Windows Forms designer adds a plain `ContextMenuStrip`, so change the type in the `.Designer.cs` file. .NET 10's check runs only after the menu is shown, so check whether the class is still needed after a migration to .NET 10.
18. **Auto-sized panel in a nested UserControl** (`AccidentalDeletionPreventionCheckControl` in `DeleteForm`): autoscaling does not scale the size of a control with `AutoSize`, so the anchored, auto-sized `FlowLayoutPanel` kept its 96-DPI width while its parent grew, and the anchor then froze that difference: at 150% the panel was two thirds of the dialog's width. The margins of its children were scaled a different number of times on each DPI path: once at a 150% launch (correct), not at all on a real 150%→100% move, and by 2.25 instead of two thirds in the startup replay on the 100% laptop (probe: a 30px margin became 102 logical pixels). The nested `UserControl` has its own `AutoScaleMode.Dpi`, and its `DeviceDpi` is still the system DPI when the form replays the DPI change, because its handle does not exist yet. Setting the control to `AutoScaleMode.Inherit` made the paths consistent but left the margins unscaled at 150%. Do not rely on WinForms to scale margins inside a nested `UserControl` across DPI changes: restore them from logical values in the form's `OnDpiScaleChanged`, and prefer a docked `TableLayoutPanel` to an anchored auto-sized panel. A `FlowLayoutPanel` with `Dock = Top` and `TopDown` flow wraps its children into columns instead.
19. **CenterScreen and the startup replay**: WinForms centers a `CenterScreen` form when it creates the window, with the size computed at the system DPI. On the 100% laptop that size (2146×1316) is larger than the work area, so the window started at the top-left corner, and the replay resized it without moving it; `Form.OnLoad` centers only modal forms again. `DpiAwareForm.ReplayDpiChange` now centers the suggested bounds in the work area of the form's monitor when `StartPosition` is `CenterScreen` (trace: `form Shown bounds=-5516,76,1432x879` on the laptop, unchanged `847,386,2146x1316` on the 150% monitor).

## Test rounds 1–10 (evidence in D:\Jorge\OneDrive\Pictures\Screenshots\)

- R1: system passes everywhere; PMv2 breaks on DPI change (no handling).
- R2: App.config fix (ApplicationConfigurationSection) → PMv2 real at runtime, DpiChanged fires; auto-resize mis-scales custom paint; Win+Shift+Arrow = total distortion.
- R3: manual coalesced form-level rescale probe FAILED (fights custom-painted controls; blank client area via keyboard move).
- R4: system mode confirmed = bitmap-scale softness on non-primary-scale monitors (Erik's #807 blur, log-proven).
- R5: PMv2 + AutoScaleMode.Dpi hypothesis CONFIRMED — startup @150% crisp; residuals scoped to custom-painted controls + cross-monitor moves. **Mode locked: PMv2 + Dpi + custom DPI-change code.**
- R6–R9: rebuilt 440-1 iterations; GetDpiForWindow startup correction works (`correction=fired` on mismatch launches); menu 33px root-caused (components gotcha) and fixed; settings confounder identified and removed.
- R10: settings removal verified (8.25pt everywhere, sxs matches GA for menus/toolbar/grid/log); tiny-treeview regression from the font-only ItemHeight formula found and fixed (`8ec4289`).

## Round 11 visual results and follow-up implementation (2026-09-27)

The latest side-by-side screenshots confirm that the main window at 150% is the only reported good result. At 100%, the dev build appears larger than GA in tabs, the Refresh button, TreeView text, and grid spacing. Launching on a 100% monitor while the primary is at 150% still looks oversized, and moving 150%→100% with the keyboard shortcut can leave the window badly laid out. Mouse moves also show oversized fonts/spacing in some areas. The Connect dialog looks generally good at 150%, but its URI editor and namespace dropdown are clipped.

The first follow-up build improved the Dashboard toolbar layout, but the user reported little visible difference. The 2026-09-27 diagnostics provide specific causes:

- 100% startup runs report TreeView and tab fonts at 12pt, while 150% startup runs report 8pt. Compare the saved TreeView font setting with GA before judging that font difference; the diagnostic line now records both actual and configured font sizes.
- After 150%→100%, a single `DpiChanged` callback is logged (`144→96`), so the move is detected. However, the callback ends with `AutoScaleDimensions` still at 144, the TreeView/tab fonts reduced to 5.33pt, and splitter distances still at 1.5× their 96-DPI logical values. The remaining failure is stale/re-scaled layout state after the event, not a missing DPI notification.
- In the 100%-startup correction scenario, `ConnectForm`'s child controls did not retain their designer-relative bounds after the whole form was scaled.

**Round 11 implementation at that point (build/tests passed; visual gate pending then):**

- Synchronize DPI `AutoScaleDimensions` after startup correction and DPI changes.
- Reapply the configured TreeView/log fonts and an 8.25pt logical main-tab font after framework scaling; preserve split-container distances using the observed old/new window DPI, including startup-correction cases where `DeviceDpiOld` may not describe the monitor the window was actually on.
- Keep Dashboard toolbar fonts and button/combo dimensions at their logical sizes per DPI, in addition to its table-based layout and grid metric updates.
- Capture ConnectForm child bounds/fonts and client size at construction, normalize them to 96-DPI logical units, then restore at the active DPI and recalculate the URI editor. This avoids multiplying an already system-DPI-scaled snapshot a second time.
- Temporary timestamped diagnostics were used during these test rounds. The diagnostic code has since been removed; the saved log files remain under `%LOCALAPPDATA%\ServiceBusExplorer\DpiDiagnostics`.

## Round 13 screenshot and log review (2026-09-27)

The latest 100% side-by-side screenshots still show larger TreeView text in the dev build. The matching 100%-startup diagnostics identify the configured TreeView font as 12pt; compare at the same Options value (8.25pt for a default comparison) before changing the app's user-configurable font behavior.

The shortcut move is now visibly improved: the diagnostics show one `144→96` transition and finish with 96-DPI splitter distances (`566` and `372` logical pixels), 8pt TreeView text, and an 8.25pt tab font. The Connect dialog is the remaining regression from this iteration. At 150%, its `ClientSize` grew from `1176×716` to `1764×1074`; the logical-layout snapshot was captured after the designer had already scaled it to 144 DPI and was then scaled again. The snapshot is now normalized to 96 DPI when captured. **That correction is included in the current commit but still needs a visual retest.**

## Round 15 screenshots/logs and DPI reconciliation (2026-10-04)

The Connect dialog's outer size and editor bounds are now correct: at 144 DPI the logs show client `1176×716`, URI `(24,72,504,26)`, and namespace selector/dropdown width `504`; at 96 DPI they show client `784×477`, URI `(16,48,336,20)`, and selector width `336`. However, OK/Cancel remain at 5.5pt while neighboring labels are 8.25pt.

The Options screenshot shows Tree View Font Size 5.50, but `UserSettings.config` contains no `treeViewFontSize` or `logFontSize` override. The 5.5pt value came from MainForm initializing the configured value from live `Font.Size`, then using it as the fallback when no config setting exists. `MainSettings.SetDefault()` specifies 8.25pt. This is an application default-initialization bug, not a deliberate user setting.

The `d35c01b` DPI reconciliation code was exercised; the Oct 10 logs contain `correctiveScaleFactor=1`. At 23:07:06, the 96→144 event starts with a 3840×2065 form, then finishes with TreeView about `2551×3595`, tabs `6981×3673`, and log `9538×1340`. The deferred pass reports a split-container client of about `9554×5069`. On the return 144→96 transition, children remain larger than the 1920×998 form client. This matches the giant/blank-window screenshot. The event DPI ratio matched the actual window ratio, but WinForms' base autoscale still magnified a child hierarchy that had already expanded with the incoming window bounds.

**Oct 18 DPI-font implementation (Release build succeeded; visual validation pending at that time):**

- Seed MainForm's configured log/TreeView font fields from `MainSettings.SetDefault()` (8.25pt), apply them as point-based fonts, and use those logical fields when opening Options. Missing config keys now resolve to the documented defaults irrespective of startup DPI.
- Calculate effective MainForm, Dashboard, ConnectForm, and ToolStrip item fonts from `actual window DPI / system DPI`. This keeps the same font scale on a 100% monitor whether the window starts there with stale `DeviceDpi` or moves there after WinForms updates it; logical options remain point sizes, and the original font is restored on return to the system-DPI monitor.
- The Oct 18 100% logs show Dashboard's header font at 5.5pt but its effective body-cell font remained 8.25pt even though `fontScale=0.6667`; set the grid, row template, row/column styles, and existing rows so each cell uses the logical DPI-adjusted font after the grid handle is created.
- After the .NET Framework 4.8 retarget, rely on native ToolStrip/ToolStripItem DPI handling for menu-item fonts, sizes, images, and dropdown layout. MainForm no longer recalculates menu-item metrics or hooks dropdown-opening events; dynamic saved connections use the default autosized menu items. *(Except the check mark image, which needs a workaround: see root cause 16.)*
- Temporary filter-textbox diagnostics were used to validate direct startup on a monitor with a different DPI from the system DPI and have now been removed with the other instrumentation.
- Use the standard WinForms FlatStyle for the Dashboard Refresh button and reapply its DPI-adjusted font after its native handle is created. Diagnostics now include the effective button font and DeviceDpi for comparison with the toolbar labels.
- MainForm and ConnectForm now declare that they manage their child layout themselves. For those forms, keep `AutoScaleDimensions` at WinForms' current `DeviceDpi` so its automatic pass is a no-op; MainForm uses the OS-provided outer bounds, explicit logical child layout, and bounded split ratios, while Connect restores its captured 96-DPI layout. Other forms retain the framework scaling path. This prevents MainForm's child hierarchy from being autoscaled after its dock/anchor layout has already responded to the new window bounds. *(Superseded on 2026-12-25: synchronizing with the new DPI before the base rescale caused the Dashboard spacing drift; see root cause 10.)*
- Re-bound the anchored main split container to logical margins and the menu/status-strip area after startup and monitor changes before laying out descendants and restoring splitter ratios.
- Set Connect's OK/Cancel and Save/Rename/Delete buttons to the standard 8.25pt dialog label font before storing their logical layout.

## Round 25 visual result (2026-10-25)

The user reports that the integrated .NET Framework 4.8 app generally looks good and its menu items resize when moving between 150% and 100% in both directions. A direct 100% startup with system DPI 150% made the filter textbox look too small. The 19:48:18 diagnostics showed `windowDpi=96`, `systemDpi=144`, and the filter's `SetFontSize` call applying the 5.5pt system-DPI ratio after startup correction; that extra call was removed. The user confirmed the latest post-fix test works.

The screenshot showed `Exception: Parameter is not valid.` around 18:09:02 while the Connect form was opening. The corresponding DPI log recorded ConnectForm startup but not the exception or a stack trace. (The 2026-12-25 probe reproduced the same message when MainForm started on the 100% laptop; see root cause 11.) The user reports the latest test after removing the app-level ToolStrip DPI/font/image scaling workarounds works with native .NET Framework 4.8 handling.

Temporary DPI logging and awareness-check P/Invokes have been removed from the application. The functional `GetDpiForWindow` P/Invoke remains because the DPI rescaling code uses it to determine the window's actual monitor DPI. Existing diagnostic log files are retained outside the repository under `%LOCALAPPDATA%\ServiceBusExplorer\DpiDiagnostics`.

## Event Grid Connect dialog (2026-11-01)

Side-by-side comparison with GA 6.3.1 found a shorter API version dropdown, taller OK/Cancel buttons, fields offset upward at 100%, and a clipped Cloud Tenant group box. Causes and fixes:

- A docked ComboBox in an AutoSize `TableLayoutPanel` row shrinks to its preferred width (116 instead of 193 logical pixels). The combo and retry textbox are now anchored, and the combo has a 193px minimum width.
- The tenant group box had a fixed height, and padded AutoSize buttons grew across monitor moves. The tenant group box and its table now autosize, and the buttons have fixed logical sizes (72×24).
- The dialog now follows the ConnectForm pattern: `OnDpiScaleChanged` restores the 96-DPI logical client size (414×442), paddings, editor widths, button sizes, and an 8.25pt DPI-adjusted font on every DPI callback. (It also declared `HandlesDpiScaleManually => true`; that switch was removed on 2026-12-25, see root cause 10.)
- `Exception: Parameter is not valid.` was logged on open because repeated DPI callbacks at the same DPI created an equal Font; `Control.Font` kept the earlier equal object, which was then disposed, and `Font.ToLogFont` failed during child handle creation. The dialog now reuses the font when the size is unchanged and disposes only replaced fonts.
- Subscription ID receives focus on open, as in GA. The tenant lookup now reads from `cloudSettingsTable`.
- Regression tests: `EventGridConnectFormTests` (tenant selection, repeated DPI layout font usability, initial focus and default API version).

The user visually confirmed the dialog matches GA at 100% and 150%, launched on or moved to either monitor, and that the exception is gone.

**Automated UI validation is available**: a temporary probe executable (compiled with `csc.exe` and the app manifest, beside a copy of the app `.exe.config` so PerMonitorV2 applies) can load the app assembly, open `MainForm`, invoke menu items, move windows between monitors, dump control bounds/focus/log text, and capture screenshots. Keep probes in the session folder, not in the repository.

## Probe review (2026-12-25)

An automated probe loads the Release build in a PerMonitorV2 process, opens MainForm (Dashboard and Explorer tabs) and 15 dialogs (17 variants), and records the bounds, fonts, and focused control of every control. Each form is opened on the 100% laptop (system DPI 144 from the 150% primary) and on the 150% primary, moved to the other monitor, and moved back. GA 6.3.1 is recorded at 100% for comparison. Forms covered: AboutForm, ChangeQueueStatusForm, ChangeStatusForm, ClipboardForm, ConnectForm, DateTimeRangeForm, DeleteForm (entity and message variants), EventGridConnectForm, FilterForm, MainForm, NewVersionAvailableForm, OptionForm, ParameterForm (rename and IoT Hub variants), ReceiveModeForm, SelectEntityForm, and TextForm.

The probe sources live outside the repository, in `C:\Users\Jorge\.copilot\session-state\16db0624-7e5b-44b5-a06e-a3910d85354d\files\dpi-probe\` (`Probe.cs`, `analyze.py`, and `FocusProbe.cs` for message-level focus traces). Compile each probe with `csc.exe` and `/win32manifest:` pointing to the app manifest, and copy the app's `.exe.config` beside it so PerMonitorV2 applies. Then run `ProbeTrace.exe run devA <bin\Release> fhd 1 <out>` and `ProbeTrace.exe run devB <bin\Release> 4k 1 <out>` (about 165 s each; an optional last argument filters dialogs by a tag regex), `ProbeDev.exe compose <out>`, and `python analyze.py <out>`, which writes `<out>\report.txt`. Nothing else may take the foreground during a run.

Differing controls per scenario, before the review and now:

| Scenario | Before | Now |
|---|---|---|
| A. Opened at 100% vs GA at 100% | 188 | 54 (8 forms identical to GA) |
| B. Opened at 150% vs opened at 100% | 247 | 152 |
| C. Moved 150%→100% vs opened at 100% | 206 | 9 |
| D. Moved 100%→150% vs opened at 150% | 185 | 4 |
| E. Round trip 100%→150%→100% vs opened at 100% | 194 | 5 |
| F. Round trip 150%→100%→150% vs opened at 150% | 5 | 0 |

- UI exceptions: one before (`Parameter is not valid` when MainForm started on the 100% laptop, root cause 11), none now.
- Initial focus: before the fix for root cause 14, dialogs opened on the 100% laptop had no focused control. Now all 17 dialog variants and both MainForm tabs focus the same control as when opened at 150%. ChangeQueueStatusForm missed it once in six runs; that miss did not recur in five reruns and is attributed to another window holding the foreground.
- Section B compares two launch DPIs, so text measurement differs (for example, the default dialog font is Microsoft Sans Serif 8pt at 144 DPI and 8.25pt at 96 DPI), which shifts AutoSize controls by a few logical pixels. These differences were not reviewed control by control.

Fixes from this review, by commit title: "Keep Dashboard DPI fonts alive while controls use them", "Disable the WinForms anchor layout high DPI improvements", "Replay the missed DPI change for forms opened on another monitor", "Keep autoscaling neutral until WinForms rescales the form", "Draw owner-drawn tab labels at the monitor's DPI", and "Give forms opened on another monitor their initial focus" (root causes 8–14).

Remaining differences from GA, all cosmetic and not fixed:

- MainForm at 100%: the status strip is 22px tall instead of 17px, so the main area is 4–5px shorter. The strip also stays 22px at 150%.
- Text-less AutoSize checkboxes (ConnectForm's `useAmqpWebSocketsCheckBox` and four in OptionForm) measure 22×21 instead of 15×14 on some paths. The glyph is drawn at the correct size, about 3px lower (.NET Framework 4.8 themed glyph measurement).
- ParameterForm controls sit 5px further left, and its labels are 267px wide instead of 400px (hardcoded constants), without visible clipping. ChangeStatusForm is 13px wider. DeleteForm's label is 4px further left, and its message variant is 3px narrower. NewVersionAvailableForm's labels sit 10–12px higher (TableLayoutPanel rework). EventGridConnectForm differs by design (the approved rework).
- Window sizes after moves are 1–2px off, from rounding in the rectangle Windows suggests.
- OptionForm has 6 tabs instead of GA's 7 because upstream removed the Authentication tab (not DPI-related).
- AboutForm's animation repaints 2.25 times as many pixels at 150% (see root cause 15).
- Focus differences from GA unrelated to DPI: MainForm's Dashboard focuses the "New version" link that only development builds show, and GA's NewVersionAvailableForm has no focused control while the reworked dialog focuses its link.

Not covered: the `Handle*`/`Test*` controls shown after selecting an entity (layer 440-2), the 12 forms marked "Not checked" above, and the ThinkPad P16 at 250%.

## View menu check mark (2026-12-26)

During the short human check on 2026-12-25, the user found the View menu items taller than GA's and the Log Window check mark cut off on the 100% laptop; the other steps passed. Root cause 16 explains it.

The probe gained a `menu` mode: `MenuDev.exe menu <label> <bin\Release | vanilla> <fhd|4k> <moves 0-2> <out>`. After launch, after a move to the other monitor, and after the move back, it opens View and, for the app, the queue context menu's Set Status submenu with Active checked. It logs the dropdown metrics, the cached check image, and the renderer's `RenderItemCheck` arguments, and it captures screenshots. `vanilla` builds a plain form whose MenuStrip mimics the View menu. `MenuGa.exe` (x86, DPI-unaware) runs GA 6.3.1. Results on the 100% laptop:

| Build | Cached check image | View menu row height | Check drawn into |
|---|---|---|---|
| GA 6.3.1 (DPI-unaware) | 16×16 | 22px | 20×20 |
| Dev before the fix | 24×24 | 30px | 16×16 (cut) |
| Plain WinForms form without app code | 24×24 | 30px | 16×16 (cut) |
| Dev with the fix | 16×16 | 22px | 16×16 |

With the fix, launched on either monitor, moved, and moved back, the View menu and the Set Status submenu use a 16×16 image with 22px rows at 100% and a 24×24 image with 34px rows at 150%. The Set Status runs also exposed root cause 17. These runs placed MainForm with `StartPosition = Manual` instead of the `CenterScreen` launch the app uses, and opened View before Set Status, so they missed two glitches that the user found later (see "Menu follow-ups (2026-12-26)").

## Context menu DPI (2026-12-26)

The probe now also logs the context menu's DPI before it is shown and captures the menu itself (`*_context_*.png`). Queue context menu, `deviceDpi / windowDpi` after showing it (runs `devFhdFix`/`dev4kFix` before the fix, `ctxFhd`/`ctx4k` with it):

| Launched on | State | Before the fix | With the fix (menu size, first row height) |
|---|---|---|---|
| 100% laptop | launched | 96 / 96 | 96 / 96 (319×464, 22px) |
| 100% laptop | moved to the 150% monitor | 96 / 144 | 144 / 144 (473×692, 34px) |
| 100% laptop | moved back | 96 / 96 | 96 / 96 (319×464, 22px) |
| 150% monitor | launched | 144 / 144 | 144 / 144 (443×654, 32px) |
| 150% monitor | moved to the 100% laptop | 144 / 96 | 96 / 96 (319×464, 22px) |
| 150% monitor | moved back | 144 / 144 | 144 / 144 (473×692, 34px) |

With the fix, the Set Status submenu keeps 16×16 checks with 22px rows at 100% and 24×24 checks with 34px rows at 150%, and both runs ended with `uiExceptions=0`. The probe did not check drop shadows yet; this fix removed the shadow the first time a menu was shown after a DPI change (see "Menu follow-ups (2026-12-26)").

Two observations, not changed in PR1:

- On the 150% primary monitor, a context menu that has not changed DPI yet is laid out with 100% paddings and margins. `ContextMenuStrip` uses the public `ToolStripDropDownMenu()` constructor, which leaves them at their 96-DPI values (decompiled `ToolStripDropDownMenu.cs:80-88, 308-311`), while the internal constructor of menu item dropdowns scales them to the system DPI (`ToolStripDropDownMenu.cs:313-330`). A DPI change scales them through `ResetScaling` (`ToolStripDropDownMenu.cs:590-602`). That is why the queue context menu measures 443×654 with 32px rows at launch on the 150% monitor and 473×692 with 34px rows after a round trip, while the View menu keeps 324×112. .NET 10's public constructor also uses 100% values (`ScaleConstants(ScaleHelper.OneHundredPercentLogicalDpi)`). Cosmetic.
- The `CheckBoxComboBox` dropdown in ConnectForm and OptionForm is a `Popup`, a `ToolStripDropDown` from a CodeProject control, so it also reads its DPI only when its handle is created. .NET 10's fix covers only `ContextMenuStrip`. Untested.

## Menu follow-ups (2026-12-26)

The user rechecked the menus on the 100% laptop on 2026-12-26. The four context menu checks passed, but three glitches remained. The probe gained a `trace` mode to explain them: `TraceDev.exe trace <label> <bin\Release | vanilla> <fhd|4k> <scenario> <out>` (logs in `out-trace3` and `out-trace4`). It launches MainForm with `CenterScreen` on the chosen monitor, as a real launch does, logs the View dropdown's layout state at each event (size, cached preferred size, `maxItemSize`, the cached check image, with call stacks), and detects drop shadows from visible `SysShadow` windows and the darkening next to the menu. Scenarios: `viewLaunch`, `ctxThenView`, `ctxStatusThenView`, `moveView`, `moveCtxView`, `ctxShadow`, `ctxShadowMove`, and `ctxCross` (MainForm spanning the laptop and the 150% monitor next to it). `vanilla` builds a plain form with a plain `ContextMenuStrip`, a copy of the first `DpiAwareContextMenuStrip`, and variants of it.

1. **Empty band below Options... on the first View opening after launch** (213×100 instead of 213×76). MainForm is built at the system DPI, which creates the 24×24 check image. When the menu bar's window is created on the laptop, WinForms lays View out at 96 DPI with that image (`ToolStripDropDownItem.cs:708-740`): 30px rows, 213×100. Opening the dropdown positions it before raising `Opening`, which caches 213×100 as its preferred size (`ToolStripDropDownItem.cs:662`, `ToolStripDropDown.cs:1547-1553`, `Control.cs:8943-8946`). The workaround's `PerformLayout()` then made the rows 22px, but `AdjustSize` (`ToolStripDropDown.cs:1371-1378`) kept the cached size. Only `ResumeLayout(false)` (`Control.cs:13293`) or a DPI change (`ToolStripDropDownMenu.cs:590-593`) clears it, which is why a round trip to the 150% monitor fixed the menu. Before "Scale menu check marks to each dropdown's DPI", View was also 213×100, with 30px rows.
2. **View rows 30px tall "at random"**: it depends on the order. When a dropdown with a checked item opens on the laptop after View was last laid out, such as the Set Status submenu that opens when the pointer rests on it in the queue context menu, it replaces the 24×24 image with a 16×16 one. View's `Opening` then found a matching image and skipped the layout, so View kept the rows computed with the 24×24 image (`ToolStripDropDownMenu.cs:406-411, 420`; `maxItemSize` is recomputed only when the dropdown is laid out, `:557-562`). It shows only below the system DPI, because at 150% the text sets the row height.
3. **No drop shadow on a context menu** the first time it is shown after it was last shown on a monitor with another DPI (after a fresh launch, it has a shadow). The first `DpiAwareContextMenuStrip` recreated the window after showing the menu. `Control.CreateParams` adds `WS_VISIBLE` for a visible control (`Control.cs:5239-5242`), so the new window was created visible and Windows never added its shadow, and `ToolStripDropDown.CreateHandle` does not make a context menu topmost (`ToolStripDropDown.cs:1443-1452`), so it also lost `WS_EX_TOPMOST`. The next show was a normal show.

Fixes: "Lay out checked menus again every time they open" (1 and 2) and "Rescale context menus before they are shown" (3; see root cause 17).

Vanilla context menu variants (`shadowVanilla4k`: shown on the 150% monitor, then MainForm moved to the laptop and the menu shown there):

| Variant | First show on the laptop | Topmost | Shadow |
|---|---|---|---|
| Plain `ContextMenuStrip` | 307×342 (150% size) | yes | yes |
| First `DpiAwareContextMenuStrip` (recreates after showing) | 227×242 | no | no |
| Same, then `HWND_TOPMOST` | 227×242 | yes | no |
| Same, then hide and show the window | 227×242 | yes | yes |
| Recreates the hidden window before showing | 227×242 | yes | yes |

`ctxCross` showed that the window's DPI is not reliable while the menu is visible either. With MainForm mostly on the 150% monitor, a menu shown on the laptop part reported `windowDpi=144`, so the plain menu and the first class kept the 150% size (307×342). With MainForm mostly on the laptop, a menu shown on the 150% monitor after the laptop reported `windowDpi=96`, so the first class kept the 100% size (227×242) there. A variant that also rechecked the window's DPI after showing recreated a correctly sized menu again on its second show and removed its shadow, so the final class compares the menu's DPI only with the monitor's, before showing.

With both fixes (`out-trace4`, all runs `uiExceptions=0`): View on the laptop is 213×76 with 22px rows on the first and second opening, after Set Status, and after a round trip, and 324×112 with 34px rows at 150%. The queue context menu, shown for the first time after a move, is recreated while hidden and shown topmost with its shadow: 319×464 on the laptop and 473×692 on the 150% monitor. It also opens at the clicked point now, because WinForms places it again with its new size when it shows it. With MainForm spanning both monitors, it has the right size and its shadow on every show. The `menu` mode from both monitors gives the check images and rows in "View menu check mark (2026-12-26)".

Observation, not changed: at launch on the 150% monitor, before any DPI change, View and Set Status draw the 24×24 check into a 20×20 rectangle (`imageScalingSize=20x20`, `RenderItemCheck ... imageRectangle=7,7,20x20 checkImage=24x24`) with a light-blue box behind it; after a round trip they use 24×24 without the box. A plain WinForms form does the same (`plain4k`), it predates both fixes (`dev4k`), and the check is not visibly cut.

## Fixed: MainForm not centered when launched on the 100% laptop (2026-12-26)

Found with the trace probe, and fixed later the same day (root cause 19); the rest of this section describes the problem. Launched with `CenterScreen` on the 100% laptop next to the 150% primary, MainForm opens at the laptop's top-left corner (`form Shown bounds=-5760,0,1432x879 windowDpi=96`) instead of centered. WinForms centers the window when it creates it, using the size computed at the system DPI (2146×1316), which is larger than the laptop's 1920×1032 work area, so the window starts at the work area's top-left corner. The startup DPI replay then shrinks it to 1432×879 but keeps that corner, and `Form.OnLoad` centers only modal forms again (decompiled `Form.cs:4354-4364`). Launched on the 150% monitor, it is centered (`form Shown bounds=847,386,2146x1316`). A possible fix is to center MainForm again after the replay when its `StartPosition` is `CenterScreen`. Decision (user, 2026-12-26): PR1 does not fix it for now; it stays a known issue for a later change.

## Decided: no Windows 7 and 8.1 support (2026-12-26)

**Final decision (user, 2026-12-26, later than the direction at the end of this section):** Windows 10 is the minimum and no fallback will be written. The manifest lists Windows 10 / 11 only. The analysis below is kept for the PR description.

PR1 calls two user32 functions that exist only on Windows 10 1607 and later:

- `GetDpiForWindow`, through `DpiAwareHelper.GetCurrentDpi`. `DpiAwareForm.OnHandleCreated` calls it for every form, and the DPI helpers call it while painting and laying out (HeaderPanel, Grouper, TabControlHelper, Dashboard).
- `AdjustWindowRectExForDpi`, in `DpiAwareForm.GetFrameSize` during the startup replay.

It also calls `GetDpiForMonitor` (shcore.dll, Windows 8.1 and later) through `DpiAwareHelper.GetMonitorDpi`, each time a context menu whose window already exists is shown again (`DpiAwareContextMenuStrip.SetVisibleCore`). Windows 7 has no shcore.dll.

.NET Framework 4.8 supports Windows 7 SP1 and Windows 8.1, and `app.manifest` declares both. Expected impact, from reading the code (not yet run on those systems): the first form's `OnHandleCreated` throws `EntryPointNotFoundException`, so the main window cannot open on Windows 7, Windows 8.1, or Windows 10 before 1607.

How .NET Framework 4.8 applies `DpiAwareness=PerMonitorV2` on older systems (decompiled `DpiHelper.SetWinformsApplicationDpiAwareness` and `InitializeDpiHelperQuirks`):

- Windows 10 1703 and later: PerMonitorV2 through `SetProcessDpiAwarenessContext`.
- Windows 8.1 to Windows 10 1607: per-monitor (V1) through `SetProcessDpiAwareness`.
- Windows 7: system aware through `SetProcessDPIAware`.
- WinForms handles DPI changes (`DpiChanged`) only on Windows 10 1703 and later.

Options: (a) fall back when the functions are missing, for example by returning `DeviceDpi` or the system DPI from `GetCurrentDpi` and `GetMonitorDpi` and skipping the replay, since WinForms does not handle DPI changes there anyway; (b) ask the maintainers on paolosalvatori/ServiceBusExplorer#440 whether Windows 7 and 8.1 must stay supported; (c) document Windows 10 1607 as the minimum. Test resources: the user has a Windows 7 machine, but no Windows 8.1 machine.

**User direction (2026-12-26):** support Windows 8.1 as the minimum, which drops Windows 7, because `GetDpiForMonitor` needs Windows 8.1. `GetDpiForWindow` and `AdjustWindowRectExForDpi` need Windows 10 1607, though, so with the current code the minimum is Windows 10 1607; supporting Windows 8.1 (and Windows 10 before 1607) needs option (a)'s fallback for those two functions. The same kind of fallback in `GetMonitorDpi` would also keep Windows 7 running. Confirm the minimum with the user and the maintainers on paolosalvatori/ServiceBusExplorer#440, then implement the fallback in PR1.

## Upstream sync and consolidation (2026-12-26)

On 2026-12-26 the user synced the fork's `main` with `upstream/main` (`318b460`, 301 commits after the old base). Upstream had added a theme layer that day (dark mode, paolosalvatori/ServiceBusExplorer#979 and earlier): `Forms/ThemedForm.cs` as the base class of every form, `UIHelpers/Theming/` (`ThemeManager`, `DarkToolStripRenderer`, `HouseStyle`), and a reorganized `MainForm` and `ConnectForm`. Upstream also moved to `src/ServiceBusExplorer.slnx`, central package versions, and 588 unit tests.

`fork-tooling` was rebased onto the new `main` without conflicts. A commit-by-commit rebase of the 50 product commits conflicted at the first commit, so, by the user's decision, `440-1-foundation` was consolidated: a merge of upstream into the old tip was resolved once (34 conflicted files), and the resulting tree was committed on top of `fork-tooling` as eight commits. Each of them builds. The 50 original commits are in the local branch `backup/440-1-foundation-pre-upstream`, which can be deleted after the user's visual recheck.

| New commit | Content | Old commits it replaces (by title) |
|---|---|---|
| "Enable PerMonitorV2 DPI awareness on .NET Framework 4.8" | Project files, `App.config`, `app.manifest` | Same title; "Disable the WinForms anchor layout high DPI improvements"; "Declare Windows 10 and 11 as the only supported systems" |
| "Add the DPI-aware form base, helper and context menu" | `DpiAwareForm`, `DpiAwareHelper`, `NativeMethods`, `DpiAwareContextMenuStrip` | "Add DpiAwareForm base...", "Replay the missed DPI change...", "Keep autoscaling neutral...", "Give forms opened on another monitor their initial focus", "Move DPI helpers...", "Scale menu check marks...", "Lay out checked menus again...", "Rescale context menus..." (both), "Center forms again after the startup DPI replay" |
| "Scale the custom-painted controls to the current DPI" | `HeaderPanel`, `Grouper`, `TabControlHelper` | "Make HeaderPanel DPI-aware...", "Scale the Grouper header arc...", "Draw owner-drawn tab labels at the monitor's DPI" |
| "Switch forms and controls to AutoScaleMode.Dpi and DpiAwareForm" | All designers, the forms' base class, the context menu types | "Switch all forms and controls to AutoScaleMode.Dpi" and the base class part of "Add DpiAwareForm base..." |
| "Make the main window follow the monitor's DPI" | `MainForm.cs`, `DashboardControl`, `SelectEntityForm.cs` | The MainForm, TreeView, font, menu and Dashboard commits, including "Keep Dashboard DPI fonts alive while controls use them" |
| "Restore the Connect dialog's layout at every DPI" | `ConnectForm.cs` | "Size the connection string text box from the ConnectForm layout" and the later Connect fixes |
| "Rework the Event Grid Connect dialog for DPI changes" | `EventGridConnectForm` and its tests | The four Event Grid dialog commits |
| "Fix the layout of the small dialogs at every DPI" | `ChangeStatusForm`, `ClipboardForm`, `DeleteForm`, `AccidentalDeletionPreventionCheckControl`, `ParameterForm`, `NewVersionAvailableForm`, `GitHubReleaseProvider` | "Scale confirmation and parameter dialogs for high DPI", "Rework NewVersionAvailableForm layout and reuse a single HttpClient", "Fix the Delete dialog's deletion check layout at every DPI" |

Older sections of this file cite the old titles; use the table to find the code.

How the conflicts were resolved:

- `DpiAwareForm` derives from `ThemedForm`, and every form keeps `DpiAwareForm` as its base class.
- `BodyFilterForm` and `EventHubArmForm` are new upstream forms built in code with `AutoScaleMode.Font` and no `AutoScaleDimensions`. They now derive from `DpiAwareForm` and use `AutoScaleMode.Dpi` with 96×96. Not tested.
- Event Grid Connect dialog: upstream removed the API version field, the logo and the `Load` handler. They were removed from the reworked layout too: the fields table has 10 rows, the logical client size is 414×388, and the first root row (22px) is empty. The test `Show_SelectsSubscriptionId` no longer checks the API version. Needs a visual check.
- `MainForm.cs`: upstream's `ThemeManager.ReplaceHostedContent` calls were kept, including their `panelLog.HeaderHeight` (the branch had changed 16 call sites to `panelMain.HeaderHeight`; both panels have a header height of 24). Apart from those lines, the diff from upstream equals the branch's earlier diff. The new `eventGridRootContextMenuStrip` is a `DpiAwareContextMenuStrip`.
- `DashboardControl`: the Refresh button uses upstream's `HouseStyle.Apply` instead of `FlatStyle.Standard` and keeps the table layout, the font and the `HandleCreated` hook; the interval combo is flat, as upstream.
- Project files: upstream's central package versions and `PlatformTarget`, with `net48` for the app and the tests (upstream targets `net472`).

Counts after the sync: 30 forms derive from `DpiAwareForm`, 43 context menus are `DpiAwareContextMenuStrip` (none is plain), 45 files use 96×96 and 6 use 144×144, and no file uses `AutoScaleMode.Font`. The product diff is 93 files.

Verification on the merged code: it builds with `src/ServiceBusExplorer.slnx`; 588 of 588 unit tests passed in one run. An earlier run had 8 failures in upstream's new window tests (`MainWindowTabsTests`, `ConnectFormEntraTests`), which open real windows and seem sensitive to other activity on the screen; they also leave error dialogs open, so warn the user before running the tests. The Delete dialog probe gave the same numbers as before the sync, MainForm opened centered on both monitors, and the View menu had the sizes in "Menu follow-ups (2026-12-26)", all with Windows in dark mode.

**Not done:** the user has not looked at the merged build. Every earlier visual check was on the old base, without the theme. A short recheck at 100% and 150%, in light and dark mode, is needed before PR1.

## Delete dialog deletion check (2026-12-26)

The user found the Delete dialog cut off on the 100% laptop when it shows the accidental deletion check (the "type the name" panel): the text did not wrap, the text box ran out of the window, and the check box was hidden. The 2026-12-25 probe review had opened `DeleteForm` only without this check. At 150% the text wrapped at two thirds of the width and the check box text was cut. Root cause 18 explains both.

Fix (now in "Fix the layout of the small dialogs at every DPI"): `AccidentalDeletionPreventionCheckControl` uses a docked `TableLayoutPanel` with one 100% column and five auto-sized rows, keeps its children's margins in 96-DPI units and restores them in `UpdateLayout(dpi, width)`, which also sets the control's size from the table's preferred height. `DeleteForm.LayoutAccidentalDeletionPreventionCheck` runs when the check is shown and from `OnDpiScaleChanged`, and sets the top of OK and Cancel itself, because their bottom anchors did not follow a client size that is set while WinForms handles a DPI change (the buttons ended 145 logical pixels below the window in the startup replay).

Probe results after the fix, launched on each monitor, moved and returned: wrapped text, margins of 3, 8 and 30 logical pixels on every path, and visible buttons. The user confirmed the dialog on both monitors. Unchanged because GA does the same: a very short message makes the dialog narrower than its buttons, and after a 150%→100% move the top panel is 2px wider than the client area.

## CheckBoxComboBox list (known issue, 2026-12-26)

`CheckBoxComboBox` is the combo box with check boxes in its list ("Selected Entities" in the Connect dialog and in Options). Its list is a `Popup`, a `ToolStripDropDown` that reads its DPI only when its handle is created. Probe results in the Connect dialog, before the upstream sync:

- Launched on either monitor: the list looks right at 100%. At 150% the rows are 24px (the text prefers 31px) and the list is 150px tall, because neither is scaled; the text is readable.
- Moved from 150% to 100%: the text keeps 9pt at the wrong DPI and is 1.5 times too large.
- Moved from 100% to 150%: the text is too small.

Nothing is cut and the list stays usable. Decision (user, 2026-12-26): not fixed in PR1; a known issue for the PR description, to fix later or if the maintainers ask.

## Scope decisions (user, 2026-12-26)

- **Windows minimum:** Windows 10. The code has no fallback for Windows 7 or 8.1, where the app cannot start, and none will be written. `app.manifest` declares Windows 10 / 11 only. State this in the PR description and in the comment on paolosalvatori/ServiceBusExplorer#440. WinForms handles DPI changes from Windows 10 version 1703.
- **MainForm start position:** fixed, no longer a known issue (root cause 19). The user confirmed it on the laptop.
- **`MessageForm` and `ContainerForm`:** not tested in PR1. They stay in layers 5 and 7 to 9.
- **Event Grid screens** (`CreateEventGridTopicForm`, `CreateEventGridSubscriptionForm`, `PublishEventForm`, `ReceiveEventForm`, and the three `HandleEventGrid*Control`s): changed but not tested in PR1; assigned to layer 440-2. The user has no Event Grid namespace. The 150% design of the six 144-DPI designers comes from upstream (`Dpi` 144×144 in two of them, `Font` 9×20 in four).
- **Not tested in PR1 and to be stated in the PR:** `CollectionEditorForm`, `EventDataForm`, `RegistrationForm`, `RegistrationsForm`, `UploadCertificateForm`, `BodyFilterForm`, `EventHubArmForm`. `DateTimeForm` has no caller in the code.
- **Status files:** update this file and the others on `fork-tooling` at the end of a session, when the user asks, or before a compaction, not after every fix. Each update costs a commit on `fork-tooling`, a rebase and a force push.
- **`GitHubReleaseProvider.cs`** (one shared `HttpClient`) is not a DPI change. The maintainers may ask to move it to its own PR.

## Claude's dialog probe (2026-12-26)

A second probe, in `C:\Users\Jorge\.claude\dpi-probe\` (outside the repository), next to Copilot's probe described in `HANDOVER.md`:

- `DialogProbe.cs`: opens six `DeleteForm` variants as modal dialogs of an owner form on the 100% laptop and the 150% monitor, moves each to the other monitor and back, and logs bounds, margins and fonts with flags for controls outside the form and cut text. With `PROBE_MODE=combo` it opens the Connect dialog and its `CheckBoxComboBox` list instead; that mode must be updated, because upstream changed the `ConnectForm` constructor.
- `build-and-run.ps1 <outName> [-SkipGa] [-App <folder>]` builds the probe for the dev build and for GA 6.3.1 and runs both. `try.ps1 <outName> [variants]` builds the app first and prints the dump.
- `TraceDev.exe` there is a rebuild of Copilot's probe.
- The probe needs `[assembly: TargetFramework(".NETFramework,Version=v4.8")]`; without it WinForms ignores `DpiAwareness` in the copied `.exe.config` and the probe runs DPI-unaware.
- Trust the `*_pw.png` screenshots (`PrintWindow`); the plain screen captures sometimes show an empty gray window.

## What remains before PR1 (upstream)

1. **Visual recheck of the merged build (user):** short look at 100% and 150%, in light and dark mode: main window, menus, Connect, Event Grid Connect (now without the API version field and the logo), the Delete dialog, and the Dashboard Refresh button. See "Upstream sync and consolidation (2026-12-26)".
2. **Diff review (user):** restarted on the eight consolidated commits, `fork-tooling...440-1-foundation`. Fix each finding in its own commit.
3. **ThinkPad P16 at 250% and Surface Pro 8 at 125% (user):** planned for 2026-12-27, with the Release folder of the merged build on a USB drive, next to GA on the same machines. Neither scale has been tested.
4. **Create `pr/440-1-foundation`:** `440-1-foundation` is now `fork-tooling` plus eight product commits on the current `upstream/main`, so the PR branch is those eight commits on `upstream/main` without the 17 `fork-tooling` commits. Fetch upstream again first, then build, test and repeat a short visual check.
5. **PR description and the comment on paolosalvatori/ServiceBusExplorer#440**, after the user's diff review: what was verified and what was not (see "Forms moved to DpiAwareForm in PR1" and "Scope decisions (user, 2026-12-26)"), the Windows 10 minimum, the known issues (`CheckBoxComboBox` list, the cosmetic differences from GA), and the question about the merge strategy.
6. **Open the upstream PR** only after the user approves both texts.

Done on 2026-12-26: the human check of the six PR1 dialogs, the Delete dialog fix, the start position fix, the Windows minimum decision, and the sync with upstream.

## Build / test / conventions

- Build: `dotnet restore src\ServiceBusExplorer.slnx`, then `dotnet build src\ServiceBusExplorer\ServiceBusExplorer.csproj -c Release --no-restore` (the MSB3884 ruleset warning and the "Upstream release baseline is unavailable" warning are benign). Upstream replaced the `.sln` file with `.slnx`.
- Test: `$env:FILE_VERSION='1.0.0.1'; dotnet test src\ServiceBusExplorer.Tests\ServiceBusExplorer.Tests.csproj -c Release --no-restore` — 588 tests since the upstream sync. Some of upstream's tests open real windows and can leave error dialogs on the screen; warn the user first.
- Run: `src\ServiceBusExplorer\bin\Release\ServiceBusExplorer.exe`.
- Commits: English, **no Co-authored-by Copilot trailer**, reference paolosalvatori/ServiceBusExplorer#440 in the body.
- TreatWarningsAsErrors=true; no new `#region`; minimal comments; CRLF; 4-space indent.
- Monitor matrix: ThinkVision E28u-20 4K@150%/100% (primary), ThinkPad P73 FullHD@100%, ThinkPad P16 4K@250% (untested); Erik: Dell 3440×1440@100% primary, Surface@125%/150%. The 100%-scale entries are mandatory per layer (the #807 revert was a 100%-scale regression).
