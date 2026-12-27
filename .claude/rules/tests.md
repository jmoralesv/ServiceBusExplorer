---
paths:
  - "src/ServiceBusExplorer.Tests/**"
---

# Test rules

- xUnit with FluentAssertions. Tests mirror the app's folders (`Forms/`, `Helpers/`).
- Name tests `Method_ExpectedBehavior` or follow the file you are adding to. Don't write Arrange, Act, or Assert comments.
- Run them with `$env:FILE_VERSION = '1.0.0.1'` set; `FileVersionShould` throws without it in Release.
- A test that creates a form or control must run it on an STA thread (see `RunOnStaThread` in `Forms/EventGridConnectFormTests.cs`) and dispose the form.
- Unit tests can cover logic that DPI code depends on, such as font lifetime, initial focus, or default values. They cannot prove a layout is right: that takes the probe and the user's check on real monitors. Don't describe a visual fix as verified because tests pass.
- Tests need no Service Bus connection. Don't add one that does.
- Upstream's window tests (for example `MainWindowTabsTests`) open real windows, are sensitive to other activity on the screen, and can leave error dialogs open. Tell the user before a run, and run again before treating a failure there as real.
