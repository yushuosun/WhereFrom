# WhereFrom 0.2.2 | Windows portable prototype

Unzip to a normal Windows folder and double-click WhereFrom.exe. Choose a downloaded
file, or drag it directly onto WhereFrom.exe in Explorer to launch and inspect it in one step.
You can also pass one quoted absolute file path to WhereFrom.exe from a terminal.
If Windows has recorded the source, the app
shows the source page and the direct download URL separately. The Copy buttons are
optional; the app does not open any URLs.

No installer, Python, browser extension, account, or network connection is required.
Requires Windows with .NET Framework 4.x (included with standard Windows 10/11).
This preview binary is unsigned. Source (WhereFrom.cs) and the local test receipt
are included for inspection.

The app only reads the selected local file's Zone.Identifier metadata. It does not read
the file content or browser history; it does not write metadata, scan directories,
send telemetry or upload files. A URL you copy can contain private query parameters.

If a browser or transfer never preserved the metadata, there is no source to recover.
A rename on the same NTFS volume passed the local fixture; copying through an archive
or moving to a file system without alternate streams may lose the information.
Actual Chrome/Edge download coverage has not been verified in this release.
