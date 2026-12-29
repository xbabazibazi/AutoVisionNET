using System;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Temalı sayı kutusu.
///
/// <c>NumericUpDown</c> kullanılmadı: o bir bileşik kontrol ve içindeki metin kutusu ile yukarı/
/// aşağı düğmeleri kendi pencerelerine sahip, Windows tarafından sistem renkleriyle çiziliyor.
/// <c>BackColor</c> vermek gövdeyi boyar ama okları ve kenarlığı açık gri bırakır; koyu temanın
/// ortasında beyaz bir kutu olarak durur. Kendi çizimimiz hem bu sorunu bitiriyor hem de okları
/// kartın geri kalanıyla aynı dilde gösteriyor.
///
/// Giriş yolları: tıklanabilir oklar, fare tekerleği, yukarı/aşağı tuşları ve doğrudan rakam
/// yazma (Backspace siler). Alan odaktan çıkınca değer sınırlara çekilir.
/// </summary>
public class ShellNumeric : Control
{
	private const int ArrowZoneWidth = 16;

	private int _value;
	private int _minimum;
	private int _maximum = 100;
	private bool _hoverUp;
	private bool _hoverDown;
	private bool _typing;
	private string _typed = string.Empty;

	public event EventHandler ValueChanged;

	public ShellNumeric()
	{
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
			| ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
			| ControlStyles.SupportsTransparentBackColor, true);
		Size = new Size(70, 26);
		TabStop = true;
		BackColor = Color.Transparent;
	}

	public int Minimum
	{
		get => _minimum;
		set { _minimum = value; Value = _value; }
	}

	public int Maximum
	{
		get => _maximum;
		set { _maximum = value; Value = _value; }
	}

	public int Increment { get; set; } = 1;

	/// <summary>Son ekine yazılan birim, ör. "sn". Sayının sağında soluk görünür.</summary>
	public string Unit { get; set; }

	public int Value
	{
		get => _value;
		set
		{
			int clamped = Math.Max(_minimum, Math.Min(_maximum, value));
			if (_value == clamped)
			{
				return;
			}
			_value = clamped;
			Invalidate();
			ValueChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>Olayı tetiklemeden atar - ayar yüklerken kullanılır.</summary>
	public void SetValueSilently(int value)
	{
		_value = Math.Max(_minimum, Math.Min(_maximum, value));
		Invalidate();
	}

	private Rectangle UpZone => new Rectangle(Width - ArrowZoneWidth, 0, ArrowZoneWidth, Height / 2);

	private Rectangle DownZone => new Rectangle(Width - ArrowZoneWidth, Height / 2, ArrowZoneWidth, Height - Height / 2);

	protected override void OnMouseMove(MouseEventArgs e)
	{
		bool up = UpZone.Contains(e.Location);
		bool down = DownZone.Contains(e.Location);
		if (up != _hoverUp || down != _hoverDown)
		{
			_hoverUp = up;
			_hoverDown = down;
			Cursor = (up || down) ? Cursors.Hand : Cursors.IBeam;
			Invalidate();
		}
		base.OnMouseMove(e);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		_hoverUp = _hoverDown = false;
		Cursor = Cursors.Default;
		Invalidate();
		base.OnMouseLeave(e);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		Focus();
		if (UpZone.Contains(e.Location))
		{
			CommitTyped();
			Value += Increment;
		}
		else if (DownZone.Contains(e.Location))
		{
			CommitTyped();
			Value -= Increment;
		}
		base.OnMouseDown(e);
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		if (Focused)
		{
			CommitTyped();
			Value += (e.Delta > 0 ? Increment : -Increment);
		}
		base.OnMouseWheel(e);
	}

	protected override bool IsInputKey(Keys keyData)
	{
		return keyData == Keys.Up || keyData == Keys.Down || base.IsInputKey(keyData);
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Up) { CommitTyped(); Value += Increment; e.Handled = true; }
		else if (e.KeyCode == Keys.Down) { CommitTyped(); Value -= Increment; e.Handled = true; }
		else if (e.KeyCode == Keys.Back && _typing)
		{
			_typed = (_typed.Length > 0) ? _typed.Substring(0, _typed.Length - 1) : string.Empty;
			Invalidate();
			e.Handled = true;
		}
		else if (e.KeyCode == Keys.Return) { CommitTyped(); e.Handled = true; }
		base.OnKeyDown(e);
	}

	protected override void OnKeyPress(KeyPressEventArgs e)
	{
		if (char.IsDigit(e.KeyChar))
		{
			if (!_typing)
			{
				_typing = true;
				_typed = string.Empty;
			}
			// 6 hane, int taşmasına yer bırakmadan her makul eşik için fazlasıyla yeterli.
			if (_typed.Length < 6)
			{
				_typed += e.KeyChar;
			}
			Invalidate();
			e.Handled = true;
		}
		base.OnKeyPress(e);
	}

	/// <summary>Yazılanı değere çevirir. Boş ya da geçersizse eski değer korunur.</summary>
	private void CommitTyped()
	{
		if (!_typing)
		{
			return;
		}
		_typing = false;
		if (int.TryParse(_typed, out int parsed))
		{
			Value = parsed;
		}
		_typed = string.Empty;
		Invalidate();
	}

	protected override void OnLostFocus(EventArgs e)
	{
		CommitTyped();
		Invalidate();
		base.OnLostFocus(e);
	}

	protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.Clear(ShellTheme.BackdropOf(this));
		ShellTheme.Smooth(g);

		Color border = Focused ? ShellTheme.AccentDim : ShellTheme.Line;
		ShellTheme.FillRounded(g, new RectangleF(0f, 0f, Width, Height), 6f, ShellTheme.Window, border);

		string text = _typing ? (_typed.Length > 0 ? _typed : "0") : _value.ToString();
		int textRight = Width - ArrowZoneWidth - 4;
		Rectangle textRect = new Rectangle(6, 0, Math.Max(0, textRight - 6), Height);

		if (!string.IsNullOrEmpty(Unit))
		{
			Size unitSize = TextRenderer.MeasureText(Unit, ShellTheme.FontSmall);
			TextRenderer.DrawText(g, Unit, ShellTheme.FontSmall,
				new Rectangle(textRight - unitSize.Width, 0, unitSize.Width, Height),
				ShellTheme.InkFaint, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
			textRect.Width = Math.Max(0, textRect.Width - unitSize.Width - 3);
		}

		TextRenderer.DrawText(g, text, ShellTheme.FontBody, textRect,
			_typing ? ShellTheme.Accent : ShellTheme.Ink,
			TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

		DrawArrow(g, UpZone, up: true, hover: _hoverUp, enabled: _value < _maximum);
		DrawArrow(g, DownZone, up: false, hover: _hoverDown, enabled: _value > _minimum);
	}

	private static void DrawArrow(Graphics g, Rectangle zone, bool up, bool hover, bool enabled)
	{
		Color color = !enabled ? ShellTheme.Line
			: hover ? ShellTheme.Accent
			: ShellTheme.InkDim;
		float cx = zone.X + zone.Width / 2f;
		float cy = zone.Y + zone.Height / 2f;
		const float w = 3.5f;
		const float h = 2.5f;
		PointF[] triangle = up
			? new[] { new PointF(cx - w, cy + h), new PointF(cx + w, cy + h), new PointF(cx, cy - h) }
			: new[] { new PointF(cx - w, cy - h), new PointF(cx + w, cy - h), new PointF(cx, cy + h) };
		using SolidBrush brush = new SolidBrush(color);
		g.FillPolygon(brush, triangle);
	}
}
