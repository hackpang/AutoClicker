# AutoClicker

A Windows desktop utility that moves the mouse pointer and clicks at a configured interval.

## Download and requirements

Download [`AutoClicker.exe`](./AutoClicker.exe) and run it on Windows with .NET Framework 4.0 or later.

**Version note:** The prebuilt executable currently in this repository predates random-time mode. This README describes the latest application behavior; the updated executable and source/build files are not included in this README-only update.

## Choose an interval mode

The app has two mutually exclusive modes. Fixed-time mode is selected by default.

### Fixed time

Enter an interval in minutes and seconds. Seconds must be an integer from 0 to 59, and the total interval must be at least 0.6 seconds.

### Random time

Enter minimum and maximum whole seconds. Both endpoints must be from 1 to 1,799 seconds, inclusive, and the minimum cannot exceed the maximum. The selected wait is inclusive of both endpoints; for example, `2`–`1000` selects a new whole-number wait from 2 through 1,000 seconds. Equal endpoints are allowed. The default `0`–`0` values mean that the range has not been configured.

The first click occurs only after the full initial wait. Random mode draws that first wait when started and draws a new wait after each completed click cycle.

## Mouse actions and controls

For each cycle, the app records the current pointer coordinates, moves 500 pixels to the right, returns to the recorded position, and performs one left click. The countdown displays the time remaining before the next cycle.

Select **Stop** to cancel future clicks. If stopped during the movement sequence, the app attempts to restore the recorded pointer position and cancels that click. If there is not enough screen space to move 500 pixels to the right, the app warns you and stops. Select **Exit** to close the app.

**Warning:** A click can activate the window or control under the pointer. Make sure the pointer is over a safe target before each interval elapses.

## Build from source

The source project must contain `AutoClicker.cs`, `build.bat`, and `CreateIcon.ps1`. On Windows, run `build.bat` from that project folder. The script generates `AutoClicker.ico` and compiles `AutoClicker.exe`.

Building requires Windows PowerShell and the .NET Framework C# compiler (`csc.exe`). The source files and build script are not currently included in this repository.

---

# 自动点击器

一款 Windows 桌面工具，可按设定的时间间隔移动鼠标指针并点击。

## 下载与系统要求

下载 [`AutoClicker.exe`](./AutoClicker.exe)，并在安装了 .NET Framework 4.0 或更高版本的 Windows 上运行。

**版本说明：** 本仓库当前提供的预编译程序早于随机时间模式。本文档描述的是最新程序行为；本次仅更新 README，未包含更新后的 EXE、源码和构建文件。

## 选择间隔模式

程序提供两个互斥模式，默认选择“固定时间”。

### 固定时间

输入分钟和秒数。秒数须为 0 到 59 的整数，间隔总时长不得少于 0.6 秒。

### 随机时间

输入最小和最大整数秒数。两个端点均须在 1 到 1799 秒范围内（含边界），且最小值不能大于最大值。抽样范围包含两个端点；例如填写 `2`–`1000`，每次会重新抽取 2 到 1000 秒之间的整数等待时间。允许最小值和最大值相等。默认的 `0`–`0` 表示尚未配置范围。

首次点击前会等待完整间隔。随机模式在启动时抽取首次等待时间，并在每个点击周期完成后重新抽取下一次等待时间。

## 鼠标操作与控制

每个周期开始时，程序记录当前鼠标坐标，向右移动 500 像素，返回记录位置，然后执行一次鼠标左键点击。倒计时显示距离下一周期的剩余时间。

点击“停止”可取消后续点击。如果在鼠标移动过程中停止，程序会尝试恢复记录的指针位置，并取消本次点击。如果屏幕右侧空间不足以移动 500 像素，程序会提示并停止。点击“退出”可关闭程序。

**注意：** 点击可能会触发鼠标指针下方的窗口或控件。请确保指针位于安全的位置，再等待间隔结束。

## 从源码构建

源码项目目录需要包含 `AutoClicker.cs`、`build.bat` 和 `CreateIcon.ps1`。在 Windows 上进入该目录并运行 `build.bat`，脚本会生成 `AutoClicker.ico` 并编译得到 `AutoClicker.exe`。

构建需要 Windows PowerShell 和 .NET Framework C# 编译器（`csc.exe`）。目前本仓库未包含源码和构建脚本。
