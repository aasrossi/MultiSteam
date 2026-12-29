# MultiSteam
<p align="right">Latest Version: 1.0 | Build: 12282026</p>

---

This is a simple Windows program that lets you play **two (2) Steam accounts** and **two (2) copies of your games** at the exact same time on **one (1) computer** — without having to download your games twice.

## Historical Tidbit

I have been playing Massively Multiplayer Online Role-Playing Games (MMO/ MMORPG) and Survival Craft games (they are essentially one in the same in my opinion) since the late 1990s. Everyone that I have met in this lifestyle/ hobby all use mule characters (characters that one might use to store a lot of collectibles or use as an alternate secondary character that fights alongside their main). For some reason a lot of gaming companies, and gaming distribution companies, do not condone the practice; citing that it gives players an unfair advantage; well, I don't know anyone with a mule character who can say their gameplay was elevated by using one or that it gave them an edge over other players in a game. Anyway, this program was created to circumvent Steam's attempt at preventing hardcore players from having mules. I mean, why should we buy a new PC or mini-pc just to utilize a second account?!

<br>

## Screenshots

### MultiSteam UI

<img width="651" height="655" alt="image" src="https://github.com/user-attachments/assets/513c7d34-5775-47f7-8dda-a6afa2c0a4c9" />


<br><br>

---

## Why Use MultiSteam?

- **No double downloads:** Normally, running two copies of a game means wasting huge amounts of hard drive space. MultiSteam links your second Steam right back to the games you already installed.

- **One click instead of a headache:** Setting up a second Steam account on one PC by hand takes a lot of steps. MultiSteam handles the launching, switching, and cleanup for you.

- **Built-in safety check:** If you use a VPN, MultiSteam can check that your VPN is turned on before it ever starts your second Steam account.

- **Fast switching:** Jump back and forth between your two game windows with a quick keyboard shortcut or your controller.

---

## How It Works (The Simple Version)

Think of MultiSteam like having **two separate desks** inside one computer:

- **Steam A (Your Main Desk):** This is your normal Steam. It runs under your normal Windows login, just like it always does.

- **Steam B (Your Second Desk):** This is your second Steam. It runs under a second local Windows login, inside its own small folder that points back to the games you already have on your PC.

Because both Steams sit at their own separate "desk," they do not bump into each other—and you do not have to download your games a second time. They work as if two independent people are controlling their own accounts; your VPN makes it believable!

---

## Key Features

- **Side-by-side Steam accounts:** Run Steam A and Steam B at the same time on a single Windows 10 or Windows 11 PC.

- **Shared game files:** Uses folder links so Steam B can launch your already-installed games without copying gigabytes of files.

- **VPN check before launch:** Can verify that your VPN is connected before starting Steam B.

- **Quick window switching:** Flip between your two game windows anytime using `Ctrl + Alt + X` or a connected controller.

- **Automatic cleanup:** When you close the game running on Steam B, MultiSteam automatically closes the second Steam for you so nothing is left running in the background.

- **Lightweight Windows app:** Built natively in C# with .NET 8 and WinForms—no heavy browser wrappers or extra bloat.

---

## Requirements

- **Operating System:** 64-bit Windows 10 or Windows 11

- **Build Tools (to build from source):** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or Visual Studio 2022 (or newer) with the **.NET desktop development** workload

- **Windows Accounts:** Your normal Windows login (for Steam A) plus a second local Windows login (for Steam B)

---

## How to Build & Publish

### Build with Visual Studio

1. Install **Visual Studio 2022** (Community, Professional, or Enterprise) and make sure the **.NET desktop development** workload is checked in the Visual Studio Installer.

2. Download or clone this repository, then double-click `MultiSteam.sln` (or open it inside Visual Studio via **File → Open → Project/Solution**).

3. In the top toolbar, switch the build configuration dropdown from **Debug** to **Release**.

4. Click **Build → Build Solution** (or press `Ctrl + Shift + B`).

5. Once the build succeeds, you can launch `MultiSteam.exe` from `MultiSteam\bin\Release\net8.0-windows\`, or press **F5** (the green **Start** button) to run it directly from Visual Studio.

---

### Build from the Command Line

Open a terminal in the repository folder and run:

```powershell
dotnet build MultiSteam\MultiSteam.csproj -c Release
```

---

### Make a Portable Copy to Share

To bundle `MultiSteam.exe`, all needed `.dll` files, and `README.md` into one ready-to-run folder:

1. Open the solution in Visual Studio, right-click the **MultiSteam** project in Solution Explorer, and click **Publish** using **FolderProfile**—or run this command in a terminal:

```powershell
dotnet publish MultiSteam\MultiSteam.csproj -p:PublishProfile=FolderProfile
```

2. Open `MultiSteam\bin\Publish\` to find your finished files. Keep the files inside `Publish` together if you move or share them (the `.pdb` file is optional).

---

## Important Note

Please check the rules for **Steam** and for **each individual game** before running multiple accounts at the same time. Some games allow it and some do not — you are responsible for following the terms of service. 

---

## Legal Disclaimer

I take zero responsibility if you lose your Steam account and/ or lose access to your games through Steam. You've been warned about the implications. Using a VPN and a second windows account does protect you a lot more than you think. However just don't brag about using this tool. It won't take much for Steam to create a patch to prevent this tool from being used. If such a patch does happen, I will update this program as needed.
