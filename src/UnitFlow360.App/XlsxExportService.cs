using System.IO;
using System.IO.Compression;
using System.Xml;

namespace UnitFlow360.App;

internal sealed record XlsxSheet(string Name, IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string?>> Rows);

internal static class XlsxExportService
{
    public static void Write(string path, IReadOnlyList<XlsxSheet> sheets)
    {
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite);
        using var zip = new ZipArchive(file, ZipArchiveMode.Create);
        XmlPart(zip, "[Content_Types].xml", w => {
            w.WriteStartElement("Types", "http://schemas.openxmlformats.org/package/2006/content-types");
            w.WriteStartElement("Default","http://schemas.openxmlformats.org/package/2006/content-types"); w.WriteAttributeString("Extension","rels"); w.WriteAttributeString("ContentType","application/vnd.openxmlformats-package.relationships+xml"); w.WriteEndElement();
            w.WriteStartElement("Default","http://schemas.openxmlformats.org/package/2006/content-types"); w.WriteAttributeString("Extension","xml"); w.WriteAttributeString("ContentType","application/xml"); w.WriteEndElement();
            w.WriteStartElement("Override","http://schemas.openxmlformats.org/package/2006/content-types"); w.WriteAttributeString("PartName","/xl/workbook.xml"); w.WriteAttributeString("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"); w.WriteEndElement();
            for(int i=0;i<sheets.Count;i++){w.WriteStartElement("Override","http://schemas.openxmlformats.org/package/2006/content-types");w.WriteAttributeString("PartName",$"/xl/worksheets/sheet{i+1}.xml");w.WriteAttributeString("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");w.WriteEndElement();}
            w.WriteEndElement();
        });
        XmlPart(zip,"_rels/.rels",w=>{w.WriteStartElement("Relationships","http://schemas.openxmlformats.org/package/2006/relationships");w.WriteStartElement("Relationship","http://schemas.openxmlformats.org/package/2006/relationships");w.WriteAttributeString("Id","rId1");w.WriteAttributeString("Type","http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument");w.WriteAttributeString("Target","xl/workbook.xml");w.WriteEndElement();w.WriteEndElement();});
        XmlPart(zip,"xl/workbook.xml",w=>{
            w.WriteStartElement("workbook","http://schemas.openxmlformats.org/spreadsheetml/2006/main");w.WriteAttributeString("xmlns","r",null,"http://schemas.openxmlformats.org/officeDocument/2006/relationships");w.WriteStartElement("sheets","http://schemas.openxmlformats.org/spreadsheetml/2006/main");
            for(int i=0;i<sheets.Count;i++){w.WriteStartElement("sheet","http://schemas.openxmlformats.org/spreadsheetml/2006/main");w.WriteAttributeString("name",SafeName(sheets[i].Name));w.WriteAttributeString("sheetId",(i+1).ToString());w.WriteAttributeString("r","id","http://schemas.openxmlformats.org/officeDocument/2006/relationships",$"rId{i+1}");w.WriteEndElement();}
            w.WriteEndElement();w.WriteEndElement();
        });
        XmlPart(zip,"xl/_rels/workbook.xml.rels",w=>{w.WriteStartElement("Relationships","http://schemas.openxmlformats.org/package/2006/relationships");for(int i=0;i<sheets.Count;i++){w.WriteStartElement("Relationship","http://schemas.openxmlformats.org/package/2006/relationships");w.WriteAttributeString("Id",$"rId{i+1}");w.WriteAttributeString("Type","http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet");w.WriteAttributeString("Target",$"worksheets/sheet{i+1}.xml");w.WriteEndElement();}w.WriteEndElement();});
        for(int i=0;i<sheets.Count;i++) XmlPart(zip,$"xl/worksheets/sheet{i+1}.xml",w=>{
            w.WriteStartElement("worksheet","http://schemas.openxmlformats.org/spreadsheetml/2006/main");w.WriteStartElement("sheetData","http://schemas.openxmlformats.org/spreadsheetml/2006/main");int n=1;Row(w,n++,sheets[i].Headers.Cast<string?>().ToArray());foreach(var r in sheets[i].Rows)Row(w,n++,r);w.WriteEndElement();w.WriteEndElement();
        });
    }
    private static void Row(XmlWriter w,int n,IReadOnlyList<string?> values){w.WriteStartElement("row","http://schemas.openxmlformats.org/spreadsheetml/2006/main");w.WriteAttributeString("r",n.ToString());for(int i=0;i<values.Count;i++){w.WriteStartElement("c","http://schemas.openxmlformats.org/spreadsheetml/2006/main");w.WriteAttributeString("r",Col(i+1)+n);w.WriteAttributeString("t","inlineStr");w.WriteStartElement("is","http://schemas.openxmlformats.org/spreadsheetml/2006/main");w.WriteStartElement("t","http://schemas.openxmlformats.org/spreadsheetml/2006/main");var s=values[i]??"";if(s.Length>0&&(char.IsWhiteSpace(s[0])||char.IsWhiteSpace(s[^1])))w.WriteAttributeString("space","http://www.w3.org/XML/1998/namespace","preserve");w.WriteString(s);w.WriteEndElement();w.WriteEndElement();w.WriteEndElement();}w.WriteEndElement();}
    private static string Col(int n){string s="";while(n>0){n--;s=(char)('A'+n%26)+s;n/=26;}return s;}
    private static string SafeName(string s){s=new string(s.Where(c=>!"[]:*?/\\".Contains(c)).ToArray()).Trim();return string.IsNullOrEmpty(s)?"Report":s[..Math.Min(31,s.Length)];}
    private static void XmlPart(ZipArchive z,string path,Action<XmlWriter> action){using var stream=z.CreateEntry(path,CompressionLevel.Optimal).Open();using var w=XmlWriter.Create(stream,new XmlWriterSettings{Encoding=new System.Text.UTF8Encoding(false),Indent=true});action(w);}
}