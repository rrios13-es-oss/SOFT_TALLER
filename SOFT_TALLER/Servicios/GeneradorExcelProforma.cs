using ClosedXML.Excel;
using SOFT_TALLER.Modelos;

namespace SOFT_TALLER.Servicios;

public class GeneradorExcelProforma {
    public byte[] Logo() {
        using var recurso=typeof(GeneradorExcelProforma).Assembly.GetManifestResourceStream("SOFT_TALLER.Recursos.logo-proforma-v1.png")??throw new InvalidOperationException("No se encontró el logo de la proforma.");
        using var salida=new MemoryStream();recurso.CopyTo(salida);return salida.ToArray();
    }

    public byte[] Generar(DatosProforma datos,byte[] logo) {
        using var libro=new XLWorkbook();
        var grupos=datos.Servicios.Chunk(4).ToList();
        for(var pagina=0;pagina<grupos.Count;pagina++)CrearHoja(libro,datos,grupos[pagina],logo,pagina+1,grupos.Count);
        libro.RecalculateAllFormulas();
        using var salida=new MemoryStream();libro.SaveAs(salida,new SaveOptions{EvaluateFormulasBeforeSaving=true});return salida.ToArray();
    }

    private static void CrearHoja(XLWorkbook libro,DatosProforma datos,LineaProforma[] lineas,byte[] logo,int pagina,int totalPaginas) {
        var hoja=libro.Worksheets.Add(totalPaginas==1?"Proforma":$"Proforma {pagina}");
        var azul=XLColor.FromHtml("#2d3550");var acento=XLColor.FromHtml("#5a7fa8");var gris=XLColor.FromHtml("#f0f2f5");var secundario=XLColor.FromHtml("#58657a");var borde=XLColor.FromHtml("#dde3ec");
        hoja.ShowGridLines=false;
        hoja.Range("A1:Z96").Style.Font.FontName="Segoe UI";
        hoja.Range("A1:Z96").Style.Font.FontSize=12;
        hoja.Range("A1:Z96").Style.Font.FontColor=azul;
        hoja.Range("A1:Z96").Style.Alignment.Vertical=XLAlignmentVerticalValues.Center;
        hoja.Columns(1,26).Width=8.12;
        hoja.Rows(1,96).Height=17.3;
        void Texto(string rango,string texto,double tamano=12,bool negrita=false,XLColor? color=null) {
            var r=hoja.Range(rango);r.Merge();r.FirstCell().Value=texto;
            r.Style.Font.FontSize=tamano;r.Style.Font.Bold=negrita;r.Style.Font.FontColor=color??azul;r.Style.Alignment.WrapText=true;
        }
        void Dinero(string rango,decimal valor,double tamano=16,XLColor? color=null) {
            var r=hoja.Range(rango);r.Merge();r.FirstCell().Value=valor;r.Style.NumberFormat.Format="\"Bs \"#,##0.00";r.Style.Font.FontSize=tamano;r.Style.Font.Bold=true;r.Style.Font.FontColor=color??azul;r.Style.Alignment.Horizontal=XLAlignmentHorizontalValues.Right;
        }
        using var imagen=new MemoryStream(logo);hoja.AddPicture(imagen).MoveTo(hoja.Cell("A2")).WithSize(130,130);
        Texto("D2:P3",datos.Taller,26,true);
        Texto("D4:P4","Soldadura y reparación de unidades",13,false,acento);
        Texto("D5:P6",$"NIT: {datos.Nit}   |   {datos.Direccion}   |   Tel.: {datos.TelefonoTaller}",10,false,secundario);
        Texto("S2:Z3","PROFORMA",26,true);hoja.Range("S2:Z6").Style.Alignment.Horizontal=XLAlignmentHorizontalValues.Right;
        Texto("S4:Z4",$"{datos.Numero} / {datos.CodigoOrden}",13,true);
        Texto("S5:Z6",$"Emisión: {datos.FechaEmision:dd/MM/yyyy HH:mm}",10,false,secundario);
        hoja.Range("A8:Z8").Style.Border.BottomBorder=XLBorderStyleValues.Medium;hoja.Range("A8:Z8").Style.Border.BottomBorderColor=acento;
        hoja.Range("A10:M15").Style.Fill.BackgroundColor=gris;hoja.Range("O10:Z15").Style.Fill.BackgroundColor=gris;
        Texto("A10:M10","DATOS DEL CLIENTE",10,true,acento);Texto("A11:M12",datos.Cliente,15,true);
        Texto("A13:M13",$"CI/NIT: {datos.DocumentoCliente}");Texto("A14:M15",$"Teléfono: {datos.TelefonoCliente}");
        Texto("O10:Z10","UNIDAD ATENDIDA",10,true,acento);Texto("O11:Z12",$"Remolque / placa: {datos.Remolque}",14,true);
        Texto("O13:Z13",$"Semirremolque: {datos.Semirremolque}");Texto("O14:Z15",$"Responsable: {datos.Responsable}");
        Texto("A17:R17","DETALLE DE SERVICIOS",12,true);
        foreach(var (r,t) in new[]{("A19:A20","N.º"),("B19:K20","DESCRIPCIÓN"),("L19:M20","CANT."),("N19:P20","P. UNITARIO"),("Q19:S20","IMPORTE")})Texto(r,t,10,true,XLColor.White);
        hoja.Range("A19:S20").Style.Fill.BackgroundColor=azul;
        for(var i=0;i<lineas.Length;i++) {
            var fila=21+i*4;var linea=lineas[i];
            if(i%2==0)hoja.Range(fila,1,fila+3,19).Style.Fill.BackgroundColor=gris;
            Texto($"A{fila}:A{fila+3}",((pagina-1)*4+i+1).ToString("00"),10,false,acento);
            Texto($"B{fila}:K{fila}",linea.Nombre,12,true);Texto($"B{fila+1}:K{fila+3}",linea.Descripcion,9,false,secundario);
            var cantidad=hoja.Range($"L{fila}:M{fila+3}");cantidad.Merge();cantidad.FirstCell().Value=linea.Cantidad;cantidad.Style.Alignment.Horizontal=XLAlignmentHorizontalValues.Right;
            Dinero($"N{fila}:P{fila+3}",linea.Precio,12);
            Dinero($"Q{fila}:S{fila+3}",linea.Subtotal,12);
            // Números y fórmula permanecen tipados; los textos nunca se interpretan como fórmulas.
            hoja.Cell(fila,17).FormulaA1=$"ROUND(L{fila}*N{fila},2)";
            hoja.Range(fila+3,1,fila+3,19).Style.Border.BottomBorder=XLBorderStyleValues.Hair;hoja.Range(fila+3,1,fila+3,19).Style.Border.BottomBorderColor=borde;
        }
        hoja.Range("U19:Z29").Style.Fill.BackgroundColor=gris;
        Texto("U19:Z20","RESUMEN ECONÓMICO",10,true,acento);
        Texto("U22:Z22","Total del trabajo",12);Dinero("U23:Z25",datos.Total,24);
        Texto("U27:Z27","Abonos recibidos",11,false,secundario);Dinero("U28:Z29",datos.Abonos,16);
        hoja.Range("U31:Z36").Style.Fill.BackgroundColor=azul;
        Texto("U31:Z32","SALDO PENDIENTE",10,true,XLColor.White);Dinero("U33:Z36",datos.Saldo,24,XLColor.White);hoja.Cell("U33").FormulaA1="ROUND(U23-U28,2)";
        Texto("U38:Z40",datos.NotaCobros,9,false,secundario);
        Texto("A39:S39","OBSERVACIONES",10,true,acento);
        Texto("A40:S42",string.IsNullOrWhiteSpace(datos.ObservacionesImpresion)?"Sin observaciones adicionales.":datos.ObservacionesImpresion,8.5,false,secundario);
        Texto("A43:S43",$"Orden terminada el {datos.FechaFinalizacion:dd/MM/yyyy HH:mm}.",10,false,secundario);
        foreach(var r in new[]{"B45:H45","T45:Y45"}){hoja.Range(r).Style.Border.TopBorder=XLBorderStyleValues.Thin;hoja.Range(r).Style.Border.TopBorderColor=borde;}
        Texto("B46:H46","Responsable del taller",10,false,secundario);Texto("T46:Y46","Cliente / conformidad",10,false,secundario);
        Texto("A47:R47",datos.EmitidaPosteriormente?"Emitida después del cierre con los datos disponibles al emitir.":"TALLER RIOS · Copia de los datos al finalizar la orden",9,false,acento);
        Texto("T47:Z47",$"Página {pagina} de {totalPaginas} · Mitad A2",9,false,acento);
        AplicarMargen(hoja);
        hoja.PageSetup.PaperSize=(XLPaperSize)66; // A2 (420 × 594 mm), código de papel de Excel.
        hoja.PageSetup.PageOrientation=XLPageOrientation.Portrait;
        hoja.PageSetup.Margins.Top=.4;hoja.PageSetup.Margins.Bottom=.4;hoja.PageSetup.Margins.Left=.4;hoja.PageSetup.Margins.Right=.4;
        hoja.PageSetup.Margins.Header=0;hoja.PageSetup.Margins.Footer=0;
        hoja.PageSetup.PrintAreas.Clear();
        hoja.PageSetup.PrintAreas.Add("A1:Z96"); // La segunda mitad queda vacía para corte/archivo.
        hoja.PageSetup.FitToPages(1,1);
        hoja.PageSetup.ShowGridlines=false;
    }

    private static void AplicarMargen(IXLWorksheet hoja) {
        var marco=hoja.Range("A1:Z48");
        marco.Style.Border.OutsideBorder=XLBorderStyleValues.Thin;
        marco.Style.Border.OutsideBorderColor=XLColor.FromHtml("#5a7fa8");
        marco.Style.Alignment.Indent=1;
        hoja.Rows(1,96).Height=17.3;
        hoja.PageSetup.Margins.Top=.4;hoja.PageSetup.Margins.Bottom=.4;
        hoja.PageSetup.Margins.Left=.4;hoja.PageSetup.Margins.Right=.4;
        hoja.PageSetup.PrintAreas.Clear();hoja.PageSetup.PrintAreas.Add("A1:Z96");
        hoja.PageSetup.FitToPages(1,1);
    }

    // Cambia únicamente el aspecto de una copia descargable; el archivo emitido no se modifica.
    public static byte[] CopiaConMargen(byte[] archivo) {
        using var libro=new XLWorkbook(new MemoryStream(archivo));
        foreach(var hoja in libro.Worksheets)AplicarMargen(hoja);
        using var salida=new MemoryStream();libro.SaveAs(salida);return salida.ToArray();
    }

}
