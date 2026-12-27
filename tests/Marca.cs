using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Traduz {
  // Gera o ícone do executável a partir do mesmo vetor que a bandeja usa.
  internal static class Marca {
    static byte[] Desenhar(int lado){
      using(var fonte=new Bitmap(lado*4,lado*4))
      using(var icone=new Bitmap(lado,lado))
      using(var destino=new MemoryStream()){
        using(var g=Graphics.FromImage(fonte))Visual.Mark(g,0,0,fonte.Width);
        using(var g=Graphics.FromImage(icone)){
          g.InterpolationMode=InterpolationMode.HighQualityBicubic;
          g.PixelOffsetMode=PixelOffsetMode.Half;
          g.DrawImage(fonte,new Rectangle(0,0,lado,lado));
        }
        icone.Save(destino,ImageFormat.Png);return destino.ToArray();
      }
    }
    public static int Main(string[] args){
      if(args.Length!=1||!Path.GetExtension(args[0]).Equals(".ico",StringComparison.OrdinalIgnoreCase))return 2;
      int[] lados={16,20,24,32,40,48,64,128,256};
      var imagens=Array.ConvertAll(lados,Desenhar);
      using(var arquivo=new BinaryWriter(File.Open(args[0],FileMode.CreateNew))){
        arquivo.Write((ushort)0);arquivo.Write((ushort)1);arquivo.Write((ushort)lados.Length);
        int inicio=6+16*lados.Length;
        for(int i=0;i<lados.Length;i++){
          var n=(byte)(lados[i]%256);
          arquivo.Write(n);arquivo.Write(n);arquivo.Write((ushort)0);
          arquivo.Write((ushort)1);arquivo.Write((ushort)32);
          arquivo.Write(imagens[i].Length);arquivo.Write(inicio);inicio+=imagens[i].Length;
        }
        foreach(var dados in imagens)arquivo.Write(dados);
      }
      // No diretório ICO, zero representa 256. O leitor legado de Icon do
      // .NET Framework escolhe 128 para essa escala, então confira o PNG gravado.
      using(var arquivo=new BinaryReader(File.OpenRead(args[0]))){
        for(int i=0;i<lados.Length;i++){
          arquivo.BaseStream.Position=6+16*i;
          int largura=arquivo.ReadByte(),altura=arquivo.ReadByte();
          arquivo.BaseStream.Position+=6;
          int tamanho=arquivo.ReadInt32(),offset=arquivo.ReadInt32();
          arquivo.BaseStream.Position=offset;
          using(var dados=new MemoryStream(arquivo.ReadBytes(tamanho)))
          using(var png=Image.FromStream(dados))
            if(png.Width!=lados[i]||png.Height!=lados[i]||largura!=lados[i]%256||altura!=largura)
              throw new InvalidDataException("Escala do ícone.");
        }
      }
      return 0;
    }
  }
}
