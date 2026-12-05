# Find the original URL of a downloaded file on Windows

**If the browser recorded it**, WhereFrom can show the page that linked to a file and the URL that delivered it. It reads the selected file's local NTFS `Zone.Identifier` stream. It does not need browsing history, a browser extension, or a file upload.

## Check a file without downloading another tool

In PowerShell, run:

```powershell
Get-Content -LiteralPath "$HOME\Downloads\iris.zip" -Stream Zone.Identifier
```

- `ReferrerUrl` is the recorded referring page.
- `HostUrl` is the recorded download URL.
- A missing stream or field is not proof the file did not come from the Internet. The browser or transfer may not have preserved it. The values are local metadata, not authenticated provenance.

If you prefer a small graphical reader and want the two links displayed separately, [download the v0.2.3 Windows portable preview](https://github.com/yushuosun/WhereFrom/releases/tag/v0.2.3). The portable preview is unsigned. Verify the release checksum before running it. Use only a file you trust for this example, and do not share private query strings from the output.

**Version note:** v0.2.3 fixes a single trailing NUL in the metadata stream, which could leave the download URL blank in v0.2.2. We verified both URLs after renaming a real Chrome download on NTFS; Edge and other browser configurations are not covered by that test.

## Try with a public file

1. In Edge or Chrome on Windows, open [UCI Iris](https://archive.ics.uci.edu/dataset/53/iris) and click **Download**. Keep the original ZIP on NTFS; do not extract it for this check.
2. Run the command above or select the ZIP in WhereFrom. The referring page should be the UCI dataset page; if both fields are present, the direct download is the dataset ZIP, not that webpage.
3. Write down whether you see both fields, one, or neither. Do not assume browsers, policy, or transfers always preserve the same fields.

[Microsoft's description of the two fields](https://techcommunity.microsoft.com/blog/microsoftthreatprotectionblog/hunting-tip-of-the-month-browser-downloads/220454) · [Mozilla platform metadata description](https://firefox-source-docs.mozilla.org/toolkit/components/downloads/index.html)
