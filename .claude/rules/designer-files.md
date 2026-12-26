---
paths:
  - "src/ServiceBusExplorer/**/*.Designer.cs"
---

# Designer files

- Keep each file's design DPI. Most designers store 96-DPI layouts with `AutoScaleMode.Dpi` and `AutoScaleDimensions = new SizeF(96F, 96F)`.
- Six Event Grid designers store 150% layouts with `144F, 144F`: `HandleEventGridNamespaceControl`, `HandleEventGridTopicControl`, `HandleEventGridSubscriptionControl`, `PublishEventForm`, `CreateEventGridTopicForm`, and `CreateEventGridSubscriptionForm`. Changing only their baseline to 96 makes them 1.5 times too large. Normalizing one means converting every stored size, location, margin, and padding, and is a decision for the user.
- Two intended exceptions use `AutoScaleMode.None`: `HandleRuleControl`, and the settings Grouper in `EventGridConnectForm`.
- New values must be in the file's own design DPI: 96-DPI pixels in a 96-DPI designer.
- The Windows Forms designer adds `System.Windows.Forms.ContextMenuStrip`. Change both the field type and the constructor call to `ServiceBusExplorer.Controls.DpiAwareContextMenuStrip`.
- `mainMenuStrip` and `statusStrip` in `MainForm` are created without the `components` container, so a loop over `components.Components` does not reach them.
- Keep the code in the shape the designer generates (`this.` qualifiers, fully qualified type names, one property per statement), so Visual Studio can still open and rewrite the file. Edit by hand only what a task needs, and keep the diff small: upstream reviews these files line by line.
- When a layout fix changes a control's `.cs` file, check whether its designer needs the matching change.
