using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

[assembly: System.Reflection.AssemblyVersion("0.2.4.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.2.4.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("0.2.4")]

internal static class Program {
  [STAThread] static int Main(string[] args) {
    Application.EnableVisualStyles();
    Application.SetCompatibleTextRenderingDefault(false);
    if(args.Length==2 && args[0]=="--self-test") {
      try { File.WriteAllText(args[1], Test(), Encoding.UTF8); return 0; }
      catch(Exception ex) { File.WriteAllText(args[1], "FAIL: "+ex, Encoding.UTF8); return 1; }
    }
    using(var w = new Window()) {
      w.Shown += delegate { w.LoadFromLaunchArguments(args); };
      Application.Run(w);
    }
    return 0;
  }
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
  static extern SafeFileHandle CreateFileW(string path,uint access,uint sharing,IntPtr attributes,uint mode,uint flags,IntPtr template);
  static FileStream OpenAds(string file, bool write) {
    var handle=CreateFileW(file+":Zone.Identifier",write?0x40000000U:0x80000000U,7,IntPtr.Zero,write?2U:3U,0,IntPtr.Zero);
    if(handle.IsInvalid) {
      int err=Marshal.GetLastWin32Error();
      handle.Dispose();
      if(err==2 || err==3) throw new FileNotFoundException();
      if(err==5) throw new UnauthorizedAccessException();
      if(err==1 || err==50) throw new NotSupportedException();
      throw new IOException("Windows error "+err+".");
    }
    return new FileStream(handle,write?FileAccess.Write:FileAccess.Read);
  }
  static void FixtureAds(string file, string data) {
    using(var fs=OpenAds(file,true)) {
      var bytes=Encoding.UTF8.GetBytes(data); fs.Write(bytes,0,bytes.Length);
    }
  }
  static byte[] FixtureBytes(string file) {
    using(var fs=OpenAds(file,false)) using(var bytes=new MemoryStream()) {
      fs.CopyTo(bytes); return bytes.ToArray();
    }
  }
  static string Test() {
    string dir = Path.Combine(Path.GetTempPath(),"WhereFromTest-"+Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(dir);
    try {
      var lines = new List<string>();
      var source = "https://example.org/report";
      var host = "https://example.org/download/report.pdf";
      string file = Path.Combine(dir,"report [1].pdf");
      File.WriteAllText(file,"WhereFrom synthetic NTFS fixture");
      FixtureAds(file,"[ZoneTransfer]\r\nZoneId=3\r\nReferrerUrl="+source+"\r\nHostUrl="+host+"\r\n");
      byte[] before = FixtureBytes(file);
      using(var w = new Window()) {
        w.CreateControl();
        if(w.Handle == IntPtr.Zero) throw new Exception("Window handle not created");
        w.LoadFromLaunchArguments(new string[]{file});
        Check(w.PathLabel.Text==Path.GetFileName(file), "Launch path containing spaces and brackets is loaded", lines);
        Check(w.Page.Text==source && w.Download.Text==host, "GUI controls display two distinct URLs", lines);
        var renamed=Path.Combine(dir,"renamed report.pdf"); File.Move(file,renamed);
        w.LoadFile(renamed);
        Check(w.Page.Text==source && w.Download.Text==host, "After same-volume rename the GUI still shows both URLs", lines);
        Check(Convert.ToBase64String(before)==Convert.ToBase64String(FixtureBytes(renamed)), "App reads metadata without changing bytes", lines);
        string none = Path.Combine(dir,"no-metadata.pdf"); File.WriteAllText(none,"fixture");
        w.LoadFile(none);
        Check(w.Page.Text=="" && w.Download.Text=="" && w.Status.Text.Contains("No source metadata on this NTFS file"), "Real NTFS file without a stream reports missing source without guessing", lines);
        Check(Program.MissingSourceStatus("NTFS",false).Contains("NTFS file"), "NTFS without a source stream says it is missing, not unsupported", lines);
        Check(Program.MissingSourceStatus("exFAT",false).Contains("cannot preserve"), "exFAT missing-stream message guides the user to the original download", lines);
        Check(!Program.MissingSourceStatus("ReFS",false).Contains("cannot preserve"), "Other drive formats are not assumed to lack streams", lines);
        Check(Program.MissingSourceStatus("exFAT",true).Contains("does not support reading"), "Explicit stream-not-supported errors show a separate diagnostic", lines);
        FixtureAds(none,"[ZoneTransfer]\nZoneId=3\nReferrerUrl=file:///secret.txt\nHostUrl=https://user:secret@example.com/\n");
        w.LoadFile(none);
        Check(w.Page.Text=="" && w.Download.Text=="", "Local-file and embedded credential URLs rejected", lines);
        FixtureAds(none,"[ZoneTransfer]\nZoneId=3\nHostUrl="+host+"\n");
        w.LoadFile(none);
        Check(w.Page.Text=="" && w.Download.Text==host, "Direct-download-only metadata is not mislabeled as a source page", lines);
        FixtureAds(none,"[ZoneTransfer]\r\nZoneId=3\r\nReferrerUrl="+source+"\r\nHostUrl="+host+"\0");
        w.LoadFile(none);
        Check(w.Page.Text==source && w.Download.Text==host,"Single terminal stream NUL preserves both URLs",lines);
        FixtureAds(none,"[ZoneTransfer]\nHostUrl=https://example.org/a\0b");
        w.LoadFile(none);
        Check(w.Download.Text=="","Embedded NUL is rejected",lines);
        FixtureAds(none,"[ZoneTransfer]\nHostUrl="+host+"\0\n");
        w.LoadFile(none);
        Check(w.Download.Text=="","A NUL at the end of a line is not removed",lines);
        FixtureAds(none,"[ZoneTransfer]\nHostUrl="+host+"\0\0");
        w.LoadFile(none);
        Check(w.Download.Text=="","Multiple terminal NULs are rejected",lines);
        FixtureAds(none,"[ZoneTransfer]\nReferrerUrl=javascript:alert(1)\nHostUrl=file:///secret.txt\0");
        w.LoadFile(none);
        Check(w.Page.Text=="" && w.Download.Text=="","Terminal NUL does not bypass scheme restrictions",lines);
        FixtureAds(none,"[ZoneTransfer]\nZoneId=3\nReferrerUrl="+new String('x',33000));
        w.LoadFile(none);
        Check(w.Page.Text=="" && w.Download.Text=="" && w.Status.Text.Contains("too large"), "Oversized input is bounded and reported", lines);
      }
      using(var empty = new Window()) {
        empty.LoadFromLaunchArguments(new string[0]);
        Check(empty.Page.Text=="" && empty.PathLabel.Text.Contains("drag one file"), "Launching without a file keeps the normal picker", lines);
        empty.LoadFromLaunchArguments(new string[]{file,file});
        Check(empty.Page.Text=="" && empty.Status.Text=="Open one file at a time.", "Multiple launch arguments do not read any file", lines);
        empty.LoadFromLaunchArguments(new string[]{"invalid"+(char)0+"path"});
        Check(empty.Page.Text=="" && empty.Status.Text=="Choose a valid local file.", "Malformed launch path is handled without crashing", lines);
      }
      lines.Insert(0, ("PASS "+lines.Count+"/"+lines.Count+" | Windows ")+Environment.OSVersion.Version+" | .NET "+Environment.Version+" | "+DateTime.UtcNow.ToString("o"));
      return string.Join(Environment.NewLine, lines.ToArray()) + Environment.NewLine + "Scope: synthetic NTFS streams and real WinForms window/controls; no browser-origin claim.";
    } finally {
      foreach(string f in Directory.GetFiles(dir)) File.Delete(f);
      Directory.Delete(dir,false);
    }
  }
  static void Check(bool ok,string message,List<string> lines) {
    if(!ok) throw new Exception(message); lines.Add("PASS: "+message);
  }
  internal static string LocalDriveFormat(string file) {
    try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(file))).DriveFormat; }
    catch(ArgumentException) { return null; }
    catch(IOException) { return null; }
    catch(UnauthorizedAccessException) { return null; }
  }
  internal static string MissingSourceStatus(string format, bool streamsUnsupported) {
    if(streamsUnsupported) return "Windows does not support reading source metadata at this location.";
    if(String.Equals(format,"NTFS",StringComparison.OrdinalIgnoreCase))
      return "No source metadata on this NTFS file. Check the original download if this is a copy.";
    if(String.Equals(format,"FAT",StringComparison.OrdinalIgnoreCase) ||
       String.Equals(format,"FAT32",StringComparison.OrdinalIgnoreCase) ||
       String.Equals(format,"exFAT",StringComparison.OrdinalIgnoreCase))
      return "No source metadata. This drive format cannot preserve it; check the original download.";
    return "No source metadata on this file. This does not identify where it came from.";
  }
  internal static Dictionary<string,string> ReadSource(string file) {
    if(String.IsNullOrWhiteSpace(file) || !Regex.IsMatch(file,@"^[A-Za-z]:[\\/]"))
      throw new IOException("Choose a file on a local drive.");
    file=Path.GetFullPath(file);
    if(file.IndexOf(':',2)>=0) throw new IOException("Choose a regular file, not a stream.");
    if(new DriveInfo(Path.GetPathRoot(file)).DriveType==DriveType.Network) throw new IOException("Network paths are not read.");
    if(!File.Exists(file)) throw new FileNotFoundException("The selected file is not available.");
    var urls=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    using(var fs = OpenAds(file,false)) {
      var bytes=new byte[32769]; int used=0,n;
      while(used<bytes.Length && (n=fs.Read(bytes,used,bytes.Length-used))>0) used+=n;
      if(used>32768) throw new IOException("Source metadata is too large.");
      using(var decoded=new StreamReader(new MemoryStream(bytes,0,used),Encoding.UTF8,true)) {
        // Chrome/Windows can terminate the entire Zone.Identifier stream with one NUL.
        string metadata=decoded.ReadToEnd();
        if(metadata.EndsWith("\0",StringComparison.Ordinal)) metadata=metadata.Substring(0,metadata.Length-1);
        using(var reader=new StringReader(metadata)) {
        bool inZone=false;
        string line;
        while((line=reader.ReadLine())!=null) {
          line=line.Trim(); if(line.StartsWith("[")){inZone=String.Equals(line,"[ZoneTransfer]",StringComparison.OrdinalIgnoreCase);continue;}
          if(!inZone) continue;
          int eq=line.IndexOf('='); if(eq<0) continue;
          string key=line.Substring(0,eq).Trim(), value=line.Substring(eq+1).Trim(); Uri u;
          if((key.Equals("ReferrerUrl",StringComparison.OrdinalIgnoreCase)||key.Equals("HostUrl",StringComparison.OrdinalIgnoreCase))
             && value.Length<=4096 && !Regex.IsMatch(value,@"[\p{Cc}\p{Cf}]")
             && Uri.TryCreate(value,UriKind.Absolute,out u)
             && (u.Scheme=="http"||u.Scheme=="https") && u.UserInfo.Length==0)
            urls[key]=value;
        }
      }
    }
    }
    return urls;
  }
}

internal sealed class Window : Form {
  internal readonly TextBox Page=new TextBox(), Download=new TextBox();
  internal readonly Label Status=new Label(), PathLabel=new Label();
  public Window(){
    Text="WhereFrom 0.2.3 | Find a file's source";
    ClientSize=new Size(640,310); MinimumSize=new Size(500,350);
    StartPosition=FormStartPosition.CenterScreen;
    Font=new Font("Segoe UI",10f);
    AllowDrop=true;
    var layout=new TableLayoutPanel { Dock=DockStyle.Fill, Padding=new Padding(16), ColumnCount=2, RowCount=9 };
    layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
    layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,86));
    Controls.Add(layout);
    var title=new Label { Text="Where did this file come from?", Font=new Font("Segoe UI",17,FontStyle.Bold), AutoSize=true };
    layout.Controls.Add(title,0,0); layout.SetColumnSpan(title,2);
    var pick=new Button { Text="Choose a file...", AutoSize=true, Margin=new Padding(3,11,3,3) };
    pick.Click += delegate { using(var dialog=new OpenFileDialog{CheckFileExists=true,Multiselect=false,Title="Choose a downloaded file"}) if(dialog.ShowDialog(this)==DialogResult.OK) LoadFile(dialog.FileName); };
    layout.Controls.Add(pick,0,1);
    PathLabel.Text="Or drag one file onto this window."; PathLabel.AutoEllipsis=true; PathLabel.Dock=DockStyle.Fill;
    layout.Controls.Add(PathLabel,0,2); layout.SetColumnSpan(PathLabel,2);
    AddRow(layout,3,"Source page (referrer)",Page);
    AddRow(layout,5,"Direct download URL",Download);
    Status.Text="Reads only the selected file's Windows metadata. Nothing is sent.";
    Status.Dock=DockStyle.Fill; layout.Controls.Add(Status,0,7); layout.SetColumnSpan(Status,2);
    DragEnter += delegate(object sender,DragEventArgs e) { if(e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy; };
    DragDrop += delegate(object sender,DragEventArgs e) { var files=e.Data.GetData(DataFormats.FileDrop) as string[]; if(files!=null && files.Length==1) LoadFile(files[0]); else { ResetSelection(); Status.Text="Drop one file at a time."; } };
  }
  void AddRow(TableLayoutPanel layout,int row,string label,TextBox box) {
    layout.Controls.Add(new Label { Text=label, AutoSize=true, Margin=new Padding(3,10,3,3) },0,row);
    box.ReadOnly=true; box.Dock=DockStyle.Fill; layout.Controls.Add(box,0,row+1);
    var copy=new Button{Text="Copy",Dock=DockStyle.Fill,Enabled=false};
    box.TextChanged += delegate { copy.Enabled=box.Text.Length>0; };
    copy.Click += delegate { try { Clipboard.SetText(box.Text); Status.Text="Copied. URLs may contain private tokens; share carefully."; } catch(Exception) { Status.Text="The clipboard is busy. Try again."; } };
    layout.Controls.Add(copy,1,row+1);
  }
  internal void LoadFromLaunchArguments(string[] args) {
    if(args.Length==1) LoadFile(args[0]);
    else if(args.Length>1) Status.Text="Open one file at a time.";
  }
  void ResetSelection() {
    Page.Text=""; Download.Text=""; PathLabel.Text="Choose a file to inspect.";
  }
  internal void LoadFile(string file){
    ResetSelection();
    try{
      PathLabel.Text=Path.GetFileName(file);
      var urls=Program.ReadSource(file); string url;
      if(urls.TryGetValue("ReferrerUrl",out url)) Page.Text=url;
      if(urls.TryGetValue("HostUrl",out url)) Download.Text=url;
      Status.Text=urls.Count>0?"Source metadata found. No browser history was read.":"No source metadata URL was recorded.";
    } catch(FileNotFoundException) { Status.Text=File.Exists(file)?Program.MissingSourceStatus(Program.LocalDriveFormat(file),false):"The selected file is not available."; }
      catch(NotSupportedException) { Status.Text=Program.MissingSourceStatus(Program.LocalDriveFormat(file),true); }
      catch(UnauthorizedAccessException) { Status.Text="Windows denied access to the selected file."; }
      catch(IOException ex) { Status.Text="Cannot read source metadata: "+ex.Message; }
      catch(ArgumentException) { Status.Text="Choose a valid local file."; }
  }
}

