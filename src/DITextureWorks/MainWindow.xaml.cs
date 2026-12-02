using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace DITextureWorks;
public partial class MainWindow : Window
{
 readonly SemaphoreSlim previewGate=new(1,1),metadataSaveGate=new(1,1);
 long previewRequest;bool fitPreview=true;string previewId="texture";
 System.Windows.Media.Imaging.BitmapSource? previewBitmap;
 long ClearPreview(){previewBitmap=null;previewRequest++;if(PreviewImage!=null)PreviewImage.Source=null;if(SavePreviewButton!=null)SavePreviewButton.IsEnabled=false;if(PreviewStatus!=null)PreviewStatus.Text="Select a resolved texture to preview.";return previewRequest;}
 void UpdatePreviewSize(){if(PreviewImage==null||PreviewScroll==null)return;PreviewScroll.HorizontalScrollBarVisibility=fitPreview?ScrollBarVisibility.Disabled:ScrollBarVisibility.Auto;PreviewScroll.VerticalScrollBarVisibility=fitPreview?ScrollBarVisibility.Disabled:ScrollBarVisibility.Auto;PreviewImage.Width=fitPreview?Math.Max(1,PreviewScroll.ActualWidth-4):previewBitmap?.PixelWidth??1;PreviewImage.Height=fitPreview?Math.Max(1,PreviewScroll.ActualHeight-4):previewBitmap?.PixelHeight??1;}
 void FitPreview(object sender,RoutedEventArgs e){fitPreview=true;UpdatePreviewSize();}
 void ActualSizePreview(object sender,RoutedEventArgs e){fitPreview=false;UpdatePreviewSize();}
 void PreviewSizeChanged(object sender,SizeChangedEventArgs e){if(fitPreview)UpdatePreviewSize();}
 void SavePreview(object sender,RoutedEventArgs e)
 {
  if(previewBitmap==null)return;var dialog=new Microsoft.Win32.SaveFileDialog{Filter="PNG image|*.png",FileName=previewId+".png"};if(dialog.ShowDialog()!=true)return;
  try{var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(previewBitmap));using var stream=File.Create(dialog.FileName);encoder.Save(stream);Note("Saved PNG: "+dialog.FileName);}catch(Exception ex){System.Windows.MessageBox.Show(ex.Message,"PNG export failed");}
 }

 TextureIndex? index; string indexPath="";CancellationTokenSource? operation;
 void ResetTextureCaches(){ClearPreview();TexturePreview.ClearCache();AssetScanner.ClearArchiveCache();}
 void Busy(bool value){Operations.IsEnabled=!value;RootBox.IsEnabled=!value;ChooseRootButton.IsEnabled=!value;ScanScopes.IsEnabled=!value;CancelButton.IsEnabled=value;}
 void CancelOperation(object sender,RoutedEventArgs e){operation?.Cancel();StatusText.Text="Cancelling...";}
 static void Beep(){try{System.Media.SystemSounds.Asterisk.Play();}catch{}}

 static string ConfigPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DITextureWorks","settings.json");
 static readonly JsonSerializerOptions JsonOptions=new(){WriteIndented=true,PropertyNameCaseInsensitive=true};
 public MainWindow():this(true){}
 public MainWindow(bool restoreSettings){InitializeComponent();InitializeScanScopes();if(!restoreSettings)return;try{if(File.Exists(ConfigPath)){var s=JsonSerializer.Deserialize<Settings>(File.ReadAllText(ConfigPath));if(s!=null){RootBox.Text=s.AssetsRoot;if(File.Exists(s.IndexFile))ReadIndex(s.IndexFile);}}}catch(Exception ex){Note(ex.Message);}}
 void InitializeScanScopes()
 {
  var defaults=new ScanOptions().Categories;
  foreach(string category in AssetScopes.Categories)
   ScanScopes.Children.Add(new System.Windows.Controls.CheckBox{Content=category,IsChecked=defaults.Contains(category),Margin=new Thickness(0,2,12,2)});
 }
 void Note(string message){Log.AppendText(message+Environment.NewLine);Log.ScrollToEnd();StatusText.Text=message;}
 void SaveSettings(){Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);File.WriteAllText(ConfigPath,JsonSerializer.Serialize(new Settings{AssetsRoot=RootBox.Text,IndexFile=indexPath},JsonOptions));}
 void ChooseRoot(object sender,RoutedEventArgs e){using var dialog=new System.Windows.Forms.FolderBrowserDialog{Description="Select PC Gold assets, game, or supported asset-type folder"};if(dialog.ShowDialog()==System.Windows.Forms.DialogResult.OK){ResetTextureCaches();RootBox.Text=dialog.SelectedPath;index=null;indexPath="";ClearPreview();AssetTree.Items.Clear();Details.Clear();SaveSettings();Note("Folder selected; build or load an index.");}}
 async void BuildIndex(object sender,RoutedEventArgs e)
 {
  if(operation!=null)return;
  string root=RootBox.Text.Trim();if(!Directory.Exists(root)){System.Windows.MessageBox.Show("Choose an existing asset folder.");return;}
  try
  {
   ResetTextureCaches();operation=new CancellationTokenSource();Busy(true);
   StatusText.Text="Indexing assets (this can take several minutes)...";Note("Scanning " + root);
   var progress=new Progress<string>(Note);var token=operation.Token;
   var options=new ScanOptions{Categories=ScanScopes.Children.OfType<System.Windows.Controls.CheckBox>().Where(c=>c.IsChecked==true).Select(c=>(string)c.Content).ToList()};
   var result=await Task.Run(()=>AssetScanner.Scan(root,message=>((IProgress<string>)progress).Report(message),token,options));
   index=result;indexPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DITextureWorks","DI_TextureWorks_Index.json");
   WriteIndex(indexPath);RenderTree();Note($"Indexed {index.Characters.Count} assets and {index.Characters.Sum(c=>c.Textures.Count)} texture references. Errors: {index.Errors.Count}");
   foreach(var err in index.Errors.Take(20))Note("Note: "+err);
  }
  catch(OperationCanceledException){Note("Scan cancelled; previous saved index retained.");}
  catch(Exception ex){System.Windows.MessageBox.Show(ex.ToString(),"Indexing error");}
  finally{operation?.Dispose();operation=null;Busy(false);Beep();}
 }
 void WriteIndex(string path){if(index==null)return;Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);string temporary=path+".partial";try{File.WriteAllText(temporary,JsonSerializer.Serialize(index,JsonOptions));File.Move(temporary,path,true);}finally{if(File.Exists(temporary))File.Delete(temporary);}indexPath=path;SaveSettings();}
 void ReadIndex(string path){ResetTextureCaches();index=JsonSerializer.Deserialize<TextureIndex>(File.ReadAllText(path),JsonOptions)??throw new InvalidDataException("Empty index");AssetScopes.Upgrade(index);if(index.Categories.Count>0)foreach(var scope in ScanScopes.Children.OfType<System.Windows.Controls.CheckBox>())scope.IsChecked=index.Categories.Contains((string)scope.Content,StringComparer.OrdinalIgnoreCase);indexPath=path;RootBox.Text=index.AssetsRoot;SaveSettings();RenderTree();Note("Loaded cached index: "+path);if(index.Version<7)Note("New optional scan categories are available. Select the sources you want and rebuild to discover additional assets (including Environments for worlds/tb_sr); loading an index does not rescan assets.");}
 void LoadIndex(object sender,RoutedEventArgs e){var d=new Microsoft.Win32.OpenFileDialog{Filter="JSON Index|*.json"};if(d.ShowDialog()==true)try{ReadIndex(d.FileName);}catch(Exception ex){System.Windows.MessageBox.Show(ex.Message);}}
 void SaveIndex(object sender,RoutedEventArgs e){if(index==null)return;var d=new Microsoft.Win32.SaveFileDialog{Filter="JSON Index|*.json",FileName="DI_TextureWorks_Index.json"};if(d.ShowDialog()==true){WriteIndex(d.FileName);Note("Saved "+d.FileName);}}
 void SearchChanged(object sender,TextChangedEventArgs e){if(AssetTree!=null)RenderTree();}
 void RenderTree()
 {
  ClearPreview();AssetTree.Items.Clear();if(index==null)return;
  var filter=SearchBox?.Text?.Trim()??"";
  foreach(var page in AssetTreePages.Build(index,filter))
   AssetTree.Items.Add(LazyNode($"{page.Name} ({page.Assets.Count})",page,node=>{
    foreach(var asset in page.Assets)
    {
     var entry=asset.Entry;
     var child=LazyNode($"{entry.Name} ({asset.Textures.Count})",entry,item=>{
      foreach(var texture in asset.Textures)item.Items.Add(new TreeViewItem{Header=texture.ToString(),Tag=texture});
     },asset.Textures.Count>0);
     child.ToolTip=entry.AssetPath;node.Items.Add(child);
    }
   }));
 }
 static TreeViewItem LazyNode(string title,object tag,Action<TreeViewItem> populate,bool hasChildren=true)
 {
  var node=new TreeViewItem{Header=title,Tag=tag,IsExpanded=false};
  if(hasChildren)
  {
   node.Items.Add(new TreeViewItem{Header="Loading..."});bool loaded=false;
   node.Expanded+=(_,e)=>{
    if(loaded||!ReferenceEquals(e.OriginalSource,node))return;
    loaded=true;node.Items.Clear();populate(node);
   };
  }
  return node;
 }

 async void SelectedChanged(object sender,RoutedPropertyChangedEventArgs<object> e)
 {
  long request=ClearPreview();
  if((e.NewValue as TreeViewItem)?.Tag is TextureEntry t)Details.Text=$"Texture ID: {t.Id}\nStatus: {t.Status}\nMaterial shader(s): {t.Material}\nSampler usage: {t.Sampler}\nMaterial decoding: {t.MaterialStatus}\nSelection: {t.SelectionReason}\nMTB source: {t.MtbSource}\nSource: {t.SourceFile}\nArchive member: {t.ArchiveMember}\n\nAll candidates:\n"+string.Join("\n",t.Sources.Select(x=>$"{x.Kind} | {x.Bytes:N0} bytes | {x.SourceFile} :: {x.ArchiveMember}"));
  else if((e.NewValue as TreeViewItem)?.Tag is CharacterEntry c)Details.Text=$"Type: {AssetScopes.Category(c)}\nAsset: {c.Name}\nPath: {c.AssetPath}\nTexture references: {c.Textures.Count}\nResolved: {c.Textures.Count(t=>t.Status=="Resolved")}";
  if(index!=null&&(e.NewValue as TreeViewItem)?.Tag is TextureEntry texture)
  {
   if(texture.Status!="Resolved"){PreviewStatus.Text="Preview unavailable: "+texture.Status+". Candidate sources are listed below.";return;}
   var snapshot=index;PreviewStatus.Text="Loading original texture...";
   try
   {
    await previewGate.WaitAsync();
    try{
    if(request!=previewRequest)return;
    var previousLocation=texture.Location;
    var decoded=await Task.Run(()=>TexturePreview.Load(snapshot,texture));
    if(request!=previewRequest)return;
    previewBitmap=decoded.Image;previewId=texture.Id;PreviewImage.Source=previewBitmap;SavePreviewButton.IsEnabled=true;
    PreviewStatus.Text=$"{previewBitmap.PixelWidth} x {previewBitmap.PixelHeight} | {decoded.Format} | {texture.Id}";UpdatePreviewSize();
    if(previousLocation!=texture.Location)await SaveMetadataAsync(snapshot);
    }finally{previewGate.Release();}
   }
   catch(Exception ex){if(request==previewRequest)PreviewStatus.Text="Preview unavailable: "+ex.GetBaseException().Message;}
  }

 }
 async Task SaveMetadataAsync(TextureIndex snapshot)
 {
  string path=indexPath;if(path.Length==0||!ReferenceEquals(index,snapshot))return;
  await metadataSaveGate.WaitAsync();string temporary=path+"."+Guid.NewGuid().ToString("N")+".partial";
  try
  {
   if(!ReferenceEquals(index,snapshot)||path!=indexPath)return;snapshot.Version=Math.Max(snapshot.Version,4);
   await Task.Run(()=>File.WriteAllText(temporary,JsonSerializer.Serialize(snapshot,JsonOptions)));
   if(ReferenceEquals(index,snapshot)&&path==indexPath)File.Move(temporary,path,true);
  }
  catch(Exception ex){Note("Could not save updated texture locations: "+ex.Message);}
  finally{try{if(File.Exists(temporary))File.Delete(temporary);}catch(IOException){}finally{metadataSaveGate.Release();}}
 }
 void ExtractSelected(object sender,RoutedEventArgs e)
 {
  if(index==null||(AssetTree.SelectedItem as TreeViewItem)?.Tag is not TextureEntry t){System.Windows.MessageBox.Show("Select a texture first.");return;}
  if(t.Status!="Resolved"){System.Windows.MessageBox.Show("This reference has no uniquely resolved texture source. It cannot be extracted yet.");return;}
  string name=t.ArchiveMember.Length>0?Path.GetFileName(t.ArchiveMember):Path.GetFileName(t.SourceFile);
  var d=new Microsoft.Win32.SaveFileDialog{FileName=name,Filter="All files|*.*"};if(d.ShowDialog()!=true)return;
  try{File.WriteAllBytes(d.FileName,AssetScanner.Extract(index,t));Note("Extracted "+d.FileName);}catch(Exception ex){System.Windows.MessageBox.Show(ex.ToString(),"Extraction failed");}
 }
 async void ExportAll(object sender,RoutedEventArgs e)
 {
  if(index==null||operation!=null)return;using var d=new System.Windows.Forms.FolderBrowserDialog{Description="Choose export destination"};if(d.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
  var idx=index;string dest=d.SelectedPath;StatusText.Text="Exporting...";
  operation=new CancellationTokenSource();var token=operation.Token;Busy(true);var progress=new Progress<string>(Note);
  try{
  var (ok,failed,failures)=await Task.Run(()=>
  {
   int ok=0,failed=0;var failures=new List<object>();
   foreach(var c in idx.Characters)foreach(var t in c.Textures.Where(t=>t.Status=="Resolved"))
   {
    token.ThrowIfCancellationRequested();
    try
    {
     string name=t.ArchiveMember.Length>0?Path.GetFileName(t.ArchiveMember):Path.GetFileName(t.SourceFile);
     string safeName=string.Concat(name.Select(ch=>Path.GetInvalidFileNameChars().Contains(ch)?'_':ch));
     string dir=Path.Combine(dest,AssetScopes.Category(c),string.Concat((c.AssetPath.Length>0?c.AssetPath:c.Name).Select(ch=>Path.GetInvalidFileNameChars().Contains(ch)?'_':ch)));
     if(c.Name is "." or ".." or "")throw new InvalidDataException("Invalid character export directory");
     Directory.CreateDirectory(dir);string target=Path.Combine(dir,t.Id+"_"+safeName);if(!Path.GetFullPath(target).StartsWith(Path.GetFullPath(dest).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Export path escapes destination");
     var bytes=AssetScanner.Extract(idx,t);if(File.Exists(target)&&!File.ReadAllBytes(target).SequenceEqual(bytes))throw new IOException("Refusing to overwrite a different existing export: "+target);File.WriteAllBytes(target,bytes);ok++;
     if(ok%10==0)((IProgress<string>)progress).Report($"Exported {ok} textures...");
    }catch(Exception ex){failed++;failures.Add(new{character=c.Name,id=t.Id,source=t.SourceFile,member=t.ArchiveMember,error=ex.Message});if(failed<=20)((IProgress<string>)progress).Report("Export failed: "+c.Name+" / "+t.Id+": "+ex.Message);}
   }
   return (ok,failed,failures);
  });
  if(failures.Count>0){string report=Path.Combine(dest,"DITextureWorks-export-errors-"+Guid.NewGuid().ToString("N")+".json");File.WriteAllText(report,JsonSerializer.Serialize(failures,JsonOptions));Note("Export failure report: "+report);}
  Note($"Export complete: {ok} succeeded, {failed} failed.");
  }catch(OperationCanceledException){Note("Export cancelled; completed files retained.");}
  catch(Exception ex){System.Windows.MessageBox.Show(ex.Message,"Export failed");}
  finally{operation.Dispose();operation=null;Busy(false);Beep();}
 }
}
