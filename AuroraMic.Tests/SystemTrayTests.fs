module AuroraMic.Tests.SystemTrayTests

open Xunit
open AuroraMic.Server

[<Fact>]
let ``shouldHideOnClose_withTrayAndNotQuitting_returnsTrue`` () =
    Assert.True(SystemTray.shouldHideOnClose true false)

[<Fact>]
let ``shouldHideOnClose_whileQuitting_returnsFalse`` () =
    Assert.False(SystemTray.shouldHideOnClose true true)

[<Fact>]
let ``shouldHideOnClose_withoutTray_returnsFalse`` () =
    Assert.False(SystemTray.shouldHideOnClose false false)

[<Fact>]
let ``showHideQuit_doNotThrowWhenNotInitialized`` () =
    SystemTray.showWindow()
    SystemTray.hideWindow()
    SystemTray.quit()
