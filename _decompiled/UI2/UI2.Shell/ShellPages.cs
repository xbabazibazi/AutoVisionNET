using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Kabuk sayfalarını kuran yardımcılar.
///
/// Bu aşamada sayfalar mevcut <c>UserControl</c>'leri olduğu gibi barındırıyor - yeniden
/// yazılmıyor, yeniden üretilmiyor, yalnızca taşınıyorlar. Böylece kabuk tek seferde devreye
/// girebiliyor ve kontrollerin yeni temaya boyanması ayrı ayrı, geri alınabilir adımlar halinde
/// yapılabiliyor.
/// </summary>
internal static class ShellPages
{
	/// <summary>
	/// Verilen kontrolleri kendi doğal boyutlarında, sığdıkça yan yana saran kaydırılabilir bir
	/// sayfaya yerleştirir.
	///
	/// Kontroller esnetilmiyor: içlerindeki çocuklar mutlak konumlu (ör. checkActive (20,25)'te),
	/// yani genişletmek onları ortada bırakıp sağda boşluk yaratırdı. Doğal boyutta bırakıp
	/// sarmak, pencere büyüdükçe daha fazla kontrolü yan yana göstermek demek - eski listede
	/// aynı anda yalnızca bir tanesi görünüyordu.
	/// </summary>
	public static Control HostControls(IEnumerable<Control> controls)
	{
		FlowLayoutPanel flow = new FlowLayoutPanel
		{
			FlowDirection = FlowDirection.LeftToRight,
			WrapContents = true,
			AutoSize = true,
			AutoSizeMode = AutoSizeMode.GrowAndShrink,
			BackColor = ShellTheme.Window,
			Padding = new Padding(10)
		};

		foreach (Control control in controls)
		{
			if (control == null)
			{
				continue;
			}
			// Eski pencereler bunları Dock.Fill ile yerleştiriyor olabilir; akış düzeninde Dock
			// kontrolü tüm satırı kaplatır ve sarma bozulur.
			control.Dock = DockStyle.None;
			control.Margin = new Padding(6);
			control.Visible = true;
			flow.Controls.Add(control);
		}

		// AutoScroll yerine kendi kaydırıcımız: sistem çubukları koyu temayı tanımıyor.
		ShellScrollPanel scroll = new ShellScrollPanel { Dock = DockStyle.Fill };
		scroll.SetContent(flow);
		return scroll;
	}
}
