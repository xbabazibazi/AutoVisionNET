using System;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Kendi kaydırma çubuğunu çizen kaydırılabilir konteyner.
///
/// <c>AutoScroll</c> kullanılmadı: onun getirdiği çubuklar Windows'un kendi kontrolleri, ayrı
/// pencereleri var ve tema tanımıyorlar - koyu zeminin kenarında açık gri bir şerit olarak
/// duruyorlardı. <c>CreateParams</c>'tan <c>WS_VSCROLL</c>'u söküp AutoScroll'u korumak da
/// mümkün değil; ikisi aynı mekanizma.
///
/// Bunun yerine tek bir içerik kontrolü barındırılıyor ve kaydırma, onun <c>Top</c>'unu
/// kaydırarak yapılıyor. İçerik kendi yüksekliğini bilmeli - <c>AutoSize</c> bir
/// <c>FlowLayoutPanel</c> bu iş için birebir.
///
/// Taban <c>Panel</c>, düz <c>Control</c> değil: bir çocuğun <c>AutoSize</c>'ını EBEVEYNİN
/// layout motoru uygular ve düz <c>Control</c>'de bu güvenilir çalışmıyordu - içerik panelinin
/// yüksekliği 0'da kalıyor, koca bir sütun boş görünüyordu. <c>AutoScroll</c> kapalı; kaydırmayı
/// zaten kendimiz yapıyoruz.
/// </summary>
public class ShellScrollPanel : Panel
{
	private const int BarWidth = 10;
	private const int ThumbWidth = 6;
	private const int MinThumbHeight = 28;
	private const int WheelStep = 48;

	private Control _content;
	private int _offset;
	private bool _hoverBar;
	private bool _dragging;
	private int _dragStartMouseY;
	private int _dragStartOffset;

	public ShellScrollPanel()
	{
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
			| ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
		BackColor = ShellTheme.Window;
		AutoScroll = false;
		TabStop = false;
	}

	/// <summary>Barındırılan içerik. İkinci kez çağrılırsa önceki sökülür (dispose edilmez).</summary>
	public void SetContent(Control content)
	{
		if (_content != null)
		{
			_content.SizeChanged -= OnContentSizeChanged;
			Controls.Remove(_content);
		}

		_content = content;
		if (_content == null)
		{
			Invalidate();
			return;
		}

		// İçerik kendi yüksekliğini AutoSize ile bildiriyor; bu panelin layout motoru onu
		// uygular. Genişliği ise aşağıda biz dayatıyoruz.
		_content.AutoSize = true;
		// AutoSizeMode Control'de yok, Panel'de var. GrowAndShrink şart: varsayılan GrowOnly
		// içerik küçüldüğünde (bir kart katlandığında) paneli küçültmez ve boş alan kalır.
		if (_content is Panel contentPanel)
		{
			contentPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
		}
		_content.Location = Point.Empty;
		_content.SizeChanged += OnContentSizeChanged;
		Controls.Add(_content);
		LayoutContent();
	}

	public Control Content => _content;

	private bool BarVisible => _content != null && _content.Height > ClientSize.Height;

	/// <summary>İçeriğin görünür alandan ne kadar taştığı - kaydırılabilecek en büyük mesafe.</summary>
	private int MaxOffset => (_content == null) ? 0 : Math.Max(0, _content.Height - ClientSize.Height);

	private void OnContentSizeChanged(object sender, EventArgs e)
	{
		// İçerik küçüldüyse (bir kart katlandı) eski kaydırma konumu boşluğa düşmüş olabilir.
		_offset = Math.Min(_offset, MaxOffset);
		LayoutContent();
	}

	/// <summary>
	/// Yerleşim yeniden girişe karşı kilit. Genişlik ölçüleri içeriğin yüksekliğini değiştiriyor,
	/// yükseklik de çubuğun görünürlüğünü, o da genişliği - yani düzeltilmezse bu üçü birbirini
	/// kovalıyor. Nitekim ilk hali tam olarak buna düştü: MinimumSize ve MaximumSize ayrı ayrı
	/// yazılırken aradaki layout yeniden girip ikisini farklı genişliklere ayarladı
	/// (min=420 / max=430) ve panel sıfır yüksekliğe çöktü - bütün bir sütun boş göründü.
	/// </summary>
	private bool _inLayout;

	private void LayoutContent()
	{
		if (_content == null || _inLayout)
		{
			return;
		}
		_inLayout = true;
		try
		{
			// Çubuk yeri HER ZAMAN ayrılıyor, görünsün görünmesin.
			//
			// Koşullu ayırmak denendi ve bir geri besleme döngüsü üretti: genişlik içeriğin
			// yüksekliğini belirliyor, yükseklik çubuğun gerekip gerekmediğini, o da genişliği.
			// AutoSize yüksekliği ebeveynin layout turunda güncellendiği için "genişliği ver,
			// yüksekliği hemen oku" da güvenilmiyor; sütunlardan biri 0 yükseklikte kilitlenip
			// tamamen boş görünüyordu. 10 pikselin bedeli bu kovalamacadan ucuz - ve içerik
			// sığdığında da aynı genişlikte kalması, çubuk çıkıp kaybolurken metnin yeniden
			// akmamasını sağlıyor.
			ApplyContentWidth(ClientSize.Width - BarWidth);

			_offset = Math.Max(0, Math.Min(_offset, Math.Max(0, _content.Height - ClientSize.Height)));
			_content.Top = -_offset;
		}
		finally
		{
			_inLayout = false;
		}
		Invalidate();
	}

	/// <summary>
	/// İçeriğin genişliğini dayatır. Yüksekliği <c>AutoSize</c> belirliyor.
	///
	/// AutoSize bir kontrole yalnızca <c>Width</c> vermek yetmez: tercih ettiği boyutu kendisi
	/// hesapladığı için verilen genişliği hemen geri alır ve sarma yanlış yerden kırılır. Min ve
	/// Max genişliği aynı değere sabitlemek, yüksekliği serbest bırakırken genişliği dayatmanın
	/// WinForms'taki yolu - ama ikisi TEK layout turunda yazılmalı. Ayrı ayrı yazıldığında
	/// aradaki tutarsız ara durum (min=420 / max=430) ölçülüyor ve panel sıfır yüksekliğe
	/// çöküyordu.
	/// </summary>
	private void ApplyContentWidth(int width)
	{
		if (width <= 0)
		{
			return;
		}
		Size pinned = new Size(width, 0);
		if (_content.MinimumSize == pinned && _content.MaximumSize == pinned)
		{
			return;
		}
		_content.SuspendLayout();
		_content.MinimumSize = pinned;
		_content.MaximumSize = pinned;
		_content.ResumeLayout(performLayout: true);
	}

	protected override void OnResize(EventArgs e)
	{
		_offset = Math.Min(_offset, MaxOffset);
		LayoutContent();
		base.OnResize(e);
	}

	private void ScrollBy(int delta)
	{
		int next = Math.Max(0, Math.Min(MaxOffset, _offset + delta));
		if (next == _offset)
		{
			return;
		}
		_offset = next;
		LayoutContent();
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		ScrollBy((e.Delta > 0 ? -1 : 1) * WheelStep);
		base.OnMouseWheel(e);
	}

	// ─────────────────────────── çubuk geometrisi ───────────────────────────

	private Rectangle BarBounds()
	{
		return new Rectangle(ClientSize.Width - BarWidth, 0, BarWidth, ClientSize.Height);
	}

	private Rectangle ThumbBounds()
	{
		if (!BarVisible)
		{
			return Rectangle.Empty;
		}
		int track = ClientSize.Height;
		// Tutamağın boyu görünen oranı anlatır; çok uzun içerikte bile yakalanabilir kalsın
		// diye bir alt sınır var.
		int height = Math.Max(MinThumbHeight, (int)((long)track * track / _content.Height));
		int travel = track - height;
		int y = (MaxOffset == 0) ? 0 : (int)((long)travel * _offset / MaxOffset);
		int x = ClientSize.Width - BarWidth + (BarWidth - ThumbWidth) / 2;
		return new Rectangle(x, y, ThumbWidth, height);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		if (BarVisible && BarBounds().Contains(e.Location))
		{
			Rectangle thumb = ThumbBounds();
			if (thumb.Contains(e.Location))
			{
				_dragging = true;
				_dragStartMouseY = e.Y;
				_dragStartOffset = _offset;
			}
			else
			{
				// Yolun boşluğuna tıklamak bir sayfa kaydırır - sistem çubuğunun davranışı.
				ScrollBy((e.Y < thumb.Y ? -1 : 1) * ClientSize.Height);
			}
		}
		base.OnMouseDown(e);
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		if (_dragging)
		{
			int track = ClientSize.Height;
			int travel = Math.Max(1, track - ThumbBounds().Height);
			int moved = e.Y - _dragStartMouseY;
			_offset = Math.Max(0, Math.Min(MaxOffset, _dragStartOffset + (int)((long)moved * MaxOffset / travel)));
			LayoutContent();
		}
		else
		{
			bool hover = BarVisible && BarBounds().Contains(e.Location);
			if (hover != _hoverBar)
			{
				_hoverBar = hover;
				Invalidate();
			}
		}
		base.OnMouseMove(e);
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		_dragging = false;
		base.OnMouseUp(e);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		if (_hoverBar)
		{
			_hoverBar = false;
			Invalidate();
		}
		base.OnMouseLeave(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.Clear(BackColor);
		if (!BarVisible)
		{
			return;
		}
		ShellTheme.Smooth(g);

		Rectangle thumb = ThumbBounds();
		Color color = _dragging ? ShellTheme.Accent
			: _hoverBar ? ShellTheme.InkDim
			: ShellTheme.Line;
		ShellTheme.FillRounded(g, thumb, ThumbWidth / 2f, color);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && _content != null)
		{
			_content.SizeChanged -= OnContentSizeChanged;
			// İçerik ödünç alınmış olabilir (gerçek UserControl'ler gibi); sahipliği burada
			// varsaymıyoruz - yalnızca aboneliği bırakıyoruz, dispose çağıran tarafın işi.
		}
		base.Dispose(disposing);
	}
}
