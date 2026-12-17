# AutoClicker

A Windows desktop utility that moves the mouse pointer and clicks at a configured interval.

## Download and requirements

Download [`AutoClicker.exe`](./AutoClicker.exe) and run it on Windows with .NET Framework 4.0 or later.

## Choose an interval mode

The app has two mutually exclusive modes. Fixed-time mode is selected by default.

### Fixed time

Enter an interval in minutes and seconds. Seconds must be an integer from 0 to 59, and the total interval must be at least 0.6 seconds.

### Random time

Enter minimum and maximum whole seconds. Both endpoints must be from 1 to 1,799 seconds, inclusive, and the minimum cannot exceed the maximum. The selected wait is inclusive of both endpoints; for example, `2`–`1000` selects a new whole-number wait from 2 through 1,000 seconds. Equal endpoints are allowed. The default `0`–`0` values mean that the range has not been configured.

The first click occurs only after the full initial wait. Random mode draws that first wait when started and draws a new wait after each completed click cycle.

## Mouse actions and controls

Choose one mouse action before starting:

- **Move right 500 px:** the app records the current pointer position, moves right by 500 pixels, returns to the origin, and clicks once. If there is not enough room to move right by 500 pixels, it skips the movement and clicks once at the origin instead of stopping.
- **Draw a circle:** enter a positive radius in pixels. The app traces a full circle around the recorded pointer position, returns to the origin, and clicks once. If the requested circle would cross the screen edge, its radius is automatically reduced to the largest one that fits. If no circle can fit, it clicks at the origin.

The countdown shows the time remaining before the next cycle. Select **Stop** to cancel the current cycle and all future clicks. If stopped during either movement, the app attempts to restore the recorded pointer position and cancels that click. Select **Exit** to close the app.

**Warning:** A click can activate the window or control under the pointer. Make sure the pointer is over a safe target before each interval elapses.

## Build from source

The repository includes `AutoClicker.cs`, `build.bat`, `CreateIcon.ps1`, and the generated `AutoClicker.ico`. On Windows, run `build.bat` from the repository folder to regenerate the icon and compile `AutoClicker.exe`.

Building requires Windows PowerShell and the .NET Framework C# compiler (`csc.exe`).

---

# 自动点击器

一款 Windows 桌面工具，可按设定的时间间隔移动鼠标指针并点击。

## 下载与系统要求

下载 [`AutoClicker.exe`](./AutoClicker.exe)，并在安装了 .NET Framework 4.0 或更高版本的 Windows 上运行。

## 选择间隔模式

程序提供两个互斥模式，默认选择“固定时间”。

### 固定时间

输入分钟和秒数。秒数须为 0 到 59 的整数，间隔总时长不得少于 0.6 秒。

### 随机时间

输入最小和最大整数秒数。两个端点均须在 1 到 1799 秒范围内（含边界），且最小值不能大于最大值。抽样范围包含两个端点；例如填写 `2`–`1000`，每次会重新抽取 2 到 1000 秒之间的整数等待时间。允许最小值和最大值相等。默认的 `0`–`0` 表示尚未配置范围。

首次点击前会等待完整间隔。随机模式在启动时抽取首次等待时间，并在每个点击周期完成后重新抽取下一次等待时间。

## 鼠标操作与控制

启动前选择一种鼠标动作：

- **右移 500 像素：** 程序记录当前鼠标位置，向右移动 500 像素，返回原点并点击一次。如果右侧空间不足 500 像素，则跳过移动，直接在原点点击一次，不会停止程序。
- **画圈：** 输入大于 0 的半径（像素）。程序以记录的位置为圆心描画完整一圈，回到原点后点击一次。如果圆会超出屏幕边界，程序会自动缩小半径到可容纳的最大值；如果没有可用画圈空间，则在原点点击。

倒计时显示距离下一周期的剩余时间。点击“停止”可取消当前周期及之后的点击。在任一移动过程中停止，程序会尝试恢复记录的鼠标位置，并取消本次点击。点击“退出”可关闭程序。

**注意：** 点击可能会触发鼠标指针下方的窗口或控件。请确保指针位于安全的位置，再等待间隔结束。

## 从源码构建

仓库包含 `AutoClicker.cs`、`build.bat`、`CreateIcon.ps1` 和生成的 `AutoClicker.ico`。在 Windows 上进入仓库目录并运行 `build.bat`，即可重新生成图标并编译 `AutoClicker.exe`。

构建需要 Windows PowerShell 和 .NET Framework C# 编译器（`csc.exe`）。
