# WhereFrom — find a downloaded file’s source URL on Windows

**Where did this file come from?** WhereFrom is a portable Windows app that shows the original download URL and referring page separately, when those fields are still saved on the selected file. It reads NTFS `Zone.Identifier` metadata (`HostUrl` and `ReferrerUrl`); it does not search browser history or guess a missing URL.

**想知道 Windows 上这个 PDF、图片或压缩包是从哪下载的？** WhereFrom 能查看文件上仍保留的实际下载地址和来源网页。文件改名后，只要原始来源记录还在，也可以尝试读取。没有记录就明确显示读不到。

[Download the Windows portable preview](https://github.com/yushuosun/WhereFrom/releases/tag/v0.2.3) · [Browse the source](https://github.com/yushuosun/WhereFrom) · [Find a download’s source without installing anything](docs/find-downloaded-file-source-windows.md)

## How to check a file

Unzip to a normal Windows folder and double-click WhereFrom.exe. Choose a downloaded
file, or drag it directly onto WhereFrom.exe in Explorer to launch and inspect it in one step.
You can also pass one quoted absolute file path to WhereFrom.exe from a terminal.
If Windows has recorded the source, the app
shows the source page and the direct download URL separately. The Copy buttons are
optional; the app does not open any URLs.

No installer, Python, browser extension, account, or network connection is required.
Requires Windows with .NET Framework 4.x (included with standard Windows 10/11).
This preview binary is unsigned. Source (WhereFrom.cs) and the Windows build test receipt
are included for inspection.

The app only reads the selected local file's Zone.Identifier metadata. It does not read
the file content or browser history; it does not write metadata, scan directories,
send telemetry or upload files. A URL you copy can contain private query parameters.

If a browser or transfer never preserved the metadata, there is no source to recover.
On Windows, we tested a real Chrome download from [UCI Iris](https://archive.ics.uci.edu/dataset/53/iris): both URLs remained readable after an NTFS rename. This is one Chrome case, not a guarantee for other browsers, policies, or file transfers. Copying through an archive or moving to a file system without alternate streams may lose the information.

## FAQ

- **Can it recover the URL if I renamed the download?** Both URLs survived a same-volume NTFS rename in the Chrome test above. The app reads metadata from the file itself, so the original filename is not required. The metadata must still be present.
- **Can it find the source if there is no `HostUrl` or `ReferrerUrl`?** No. WhereFrom is a viewer, not a recovery tool. A copy, archive extraction, browser setting, or different filesystem may leave no URL to read.
- **Does it upload my file, read browser history, or open the URL?** No. It reads the selected file’s metadata locally. Links may contain private information, so check them before sharing.
