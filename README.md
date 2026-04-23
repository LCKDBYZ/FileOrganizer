# File Organizer

A simple automatic file organizer for Windows, written in C#.

## What it does

Watches a source folder and automatically moves files into organized subfolders based on file type, date, or both. New files are detected and sorted in real time.

## Features

- Organizes files by **type** (Images, Documents, Videos, Music, Archives, Programs, Code)
- Organizes files by **date** — today's date or the file's creation date or none
- Watches for **new files** and sorts them automatically
- Fully configurable via the built-in **Settings menu**
- Unknown file types are moved to an `Other` folder

## Usage

On first launch it will use these default settings:

| Setting | Default |
|---|---|
| Source Directory | `~/Downloads` |
| Destination Directory | `~/SortedDownloads` |
| Organize By Date | Today |
| Organize By Type | Yes |
| Organize Existing Files | Yes |
| Wait For New Files | Yes |

You can change any of these from the **Settings** menu inside the app.
