#Requires AutoHotkey v2.0
#SingleInstance Force
#NoTrayIcon
DetectHiddenWindows true
SetTitleMatchMode 2
EnsureController() {
    ; Restore only a missing controller.
    if WinExist(A_MyDocuments "\AutoHotkey\CornerVolume.ahk ahk_class AutoHotkey")
        return
    Run '"' A_AhkPath '" "' A_MyDocuments '\AutoHotkey\CornerVolume.ahk"', A_MyDocuments "\AutoHotkey"
}
EnsureController()
SetTimer EnsureController, 10000
OnMessage(0x218, ResumeCheck)
ResumeCheck(event, *) {
    if event = 7 || event = 18
        SetTimer () => EnsureController(), -2000
}


