# AutoClicker

A Windows desktop utility that moves the mouse pointer and clicks at a configured interval.

## Download

Download [`AutoClicker.exe`](./AutoClicker.exe) from this repository and run it on Windows.

## Features

- Set an interval in minutes and seconds. Seconds must be from 0 to 59; the total interval must be at least 0.6 seconds.
- The first click happens only after the full interval has elapsed.
- On each cycle, the app records the current pointer position, moves 500 pixels to the right, returns to the recorded position, and performs one left click.
- The Stop button remains available while the pointer is moving. Stopping during the movement sequence restores the recorded position and cancels that click.
- If there is not enough screen space to move 500 pixels to the right, the app warns you and stops.

## Requirements and usage

- Windows with .NET Framework 4.0 or later.
- Enter the interval, then select **Start**. Select **Stop** to stop the timer, or **Exit** to close the app.

**Warning:** A click can activate the window or control under the pointer. Make sure the pointer is over a safe target before each interval elapses.

---

# 自动点击器

一款 Windows 桌面工具，可按设定的时间间隔移动鼠标指针并点击。

## 下载

从本仓库下载 [`AutoClicker.exe`](./AutoClicker.exe)，然后在 Windows 上运行。

## 功能

- 可设置分钟和秒数；秒数须为 0 到 59，间隔总时长不得少于 0.6 秒。
- 启动后等待完整间隔，不会立即点击。
- 每次触发时，程序记录当前鼠标坐标，向右移动 500 像素，返回记录位置，然后执行一次鼠标左键点击。
- 鼠标移动期间仍可点击“停止”；此时程序会恢复记录位置并取消本次点击。
- 如果屏幕右侧空间不足以移动 500 像素，程序会提示并停止。

## 系统要求与使用方法

- Windows，且安装 .NET Framework 4.0 或更高版本。
- 输入间隔后点击“开始”。点击“停止”停止计时，或点击“退出”关闭程序。

**注意：** 点击可能会触发鼠标指针下方的窗口或控件。请确保指针位于安全的位置，再等待间隔结束。
