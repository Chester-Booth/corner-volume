#Requires AutoHotkey v2.0
#SingleInstance Force
A_IconTip := "Corner Volume"
DetectHiddenWindows true
renderer := 0
startingRenderer := false
lastLevel := -1
lastMute := -1
logPath := EnvGet("LOCALAPPDATA") "\CornerVolumeUI\events.log"
LogEvent(message) {
    global logPath
    try FileAppend FormatTime(, "yyyy-MM-dd HH:mm:ss") " " message "`n", logPath
}
LogEvent("Controller started")
OnExit((reason, code) => LogEvent("Controller exit: " reason " " code))
StartRenderer() {
    global renderer, startingRenderer
    if startingRenderer
        return 0
    startingRenderer := true
    try {
        ; Avoid passing "Hide" so Windows does not pass SW_HIDE in STARTUPINFO to the WinUI process.
        Run '"' EnvGet('LOCALAPPDATA') '\CornerVolumeUI\Corner.exe" ' DllCall("GetCurrentProcessId"),,, &renderer
        return WinWait("CornerVolumeReady ahk_pid " renderer,,4)
    } finally {
        startingRenderer := false
    }
}
DisplayLevel(force := true) {
    global renderer, lastLevel, lastMute
    level := Round(SoundGetVolume())
    muted := SoundGetMute()
    if !force && level = lastLevel && muted = lastMute
        return
    id := WinExist("CornerVolumeReady ahk_pid " renderer)
    if !id && (!renderer || !ProcessExist(renderer))
        id := StartRenderer()
    if !id
        return
    PostMessage 0x8042, level, muted,, id
    SetTimer CheckOverlay, -200
    lastLevel := level
    lastMute := muted
}
CheckOverlay() {
    global renderer
    static lastRetry := -30000
    id := WinExist("CornerVolumeReady ahk_pid " renderer)
    ; A deliberately dismissed popup is hidden. Only recover a visible window that lost topmost.
    if !id || !DllCall("IsWindowVisible","ptr",id) || (WinGetExStyle(id) & 8)
        return
    if A_TickCount - lastRetry < 30000
        return
    lastRetry := A_TickCount
    LogEvent("Popup lost topmost status, restarting renderer")
    try {
        ProcessClose renderer
        ProcessWaitClose renderer, 2
        if StartRenderer()
            DisplayLevel()
    } catch Error as err {
        LogEvent(err.Message)
    }
}
WatchVolume() {
    ; Hardware controls can change the audio endpoint without sending a key.
    try DisplayLevel(false)
}
try {
    lastLevel := Round(SoundGetVolume())
    lastMute := SoundGetMute()
}
try StartRenderer()
SetTimer WatchVolume, 120
if A_Args.Length {
    DisplayLevel()
    Sleep 1500
    ExitApp
}
*Volume_Up::Adjust(2)
*Volume_Down::Adjust(-2)
*Volume_Mute::Adjust(0)

Adjust(delta) {
    try {
        if delta {
            SoundSetVolume Max(0, Min(100, Round(SoundGetVolume()) + delta))
            if SoundGetMute()
                SoundSetMute false
        } else
            SoundSetMute -1
        DisplayLevel()
    } catch Error as err {
        TrayTip err.Message, "Corner Volume"
    }
}





