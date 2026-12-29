using System;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Hap biçimli aç/kapa anahtarı — maketteki toggle. Mevcut panellerde kullanılan
/// <c>CheckBox { Appearance = Button }</c> kalıbının yerini alır: o kalıp "Enable" yazan bir
/// düğmeydi ve açık/kapalı farkı yalnızca arka plan renginden okunuyordu. Burada durum hem
/// renkten hem de topuzun konumundan okunuyor, yani renk körü bir operatör için de ayırt edilir.
/// </summary>
public class PillToggle : Control
{
	private const int AnimationIntervalMs = 15;

	/// <summary>Kayma süresi. Kısa tutuldu: anahtar tıklandığı anda cevap vermiş hissettirmeli.</summary>
	private const int AnimationDurationMs = 130;

	private bool _checked;

	/// <summary>Topuzun konumu: 0 = sol (kapalı), 1 = sağ (açık). Animasyon bunu sürükler.</summary>
	private float _position;

	private Timer _animator;

	private DateTime _animationStartUtc;

	private float _animationFrom;

	public event EventHandler CheckedChanged;

	public PillToggle()
	{
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
			| ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
			| ControlStyles.SupportsTransparentBackColor, true);
		Size = new Size(40, 22);
		Cursor = Cursors.Hand;
		TabStop = true;
		BackColor = Color.Transparent;
	}

	public bool Checked
	{
		get
		{
			return _checked;
		}
		set
		{
			SetChecked(value, animate: false);
		}
	}

	/// <summary>Kullanıcı tıklamasıyla aynı yolu izler ama olayı tetiklemez - ayar yüklerken kullanılır.</summary>
	public void SetCheckedSilently(bool value)
	{
		_checked = value;
		_position = (value ? 1f : 0f);
		StopAnimator();
		Invalidate();
	}

	private void SetChecked(bool value, bool animate)
	{
		if (_checked == value)
		{
			return;
		}
		_checked = value;
		if (animate && ShellTheme.AnimationsEnabled && IsHandleCreated)
		{
			StartAnimation();
		}
		else
		{
			_position = (value ? 1f : 0f);
			StopAnimator();
			Invalidate();
		}
		CheckedChanged?.Invoke(this, EventArgs.Empty);
	}

	private void StartAnimation()
	{
		_animationFrom = _position;
		_animationStartUtc = DateTime.UtcNow;
		if (_animator == null)
		{
			_animator = new Timer { Interval = AnimationIntervalMs };
			_animator.Tick += OnAnimatorTick;
		}
		_animator.Start();
	}

	private void StopAnimator()
	{
		_animator?.Stop();
	}

	private void OnAnimatorTick(object sender, EventArgs e)
	{
		float target = (_checked ? 1f : 0f);
		double elapsed = (DateTime.UtcNow - _animationStartUtc).TotalMilliseconds;
		float t = (float)Math.Min(1.0, elapsed / AnimationDurationMs);
		// Yumuşak giriş/çıkış: sabit hızda kayma mekanik duruyor.
		float eased = t * t * (3f - 2f * t);
		_position = _animationFrom + (target - _animationFrom) * eased;
		if (t >= 1f)
		{
			_position = target;
			StopAnimator();
		}
		Invalidate();
	}

	protected override void OnClick(EventArgs e)
	{
		SetChecked(!_checked, animate: true);
		base.OnClick(e);
	}

	protected override bool IsInputKey(Keys keyData)
	{
		// Space ve Enter normalde forma gider; anahtarın klavyeyle de çevrilebilmesi için
		// burada yakalanmaları gerekiyor.
		return keyData == Keys.Space || keyData == Keys.Enter || base.IsInputKey(keyData);
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
		{
			SetChecked(!_checked, animate: true);
			e.Handled = true;
		}
		base.OnKeyDown(e);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		Focus();
		base.OnMouseDown(e);
	}

	protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }

	protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.Clear(ShellTheme.BackdropOf(this));
		ShellTheme.Smooth(g);

		RectangleF track = new RectangleF(0f, 0f, Width, Height);
		float radius = Height / 2f;
		Color trackColor = ShellTheme.Mix(ShellTheme.SwitchOff, ShellTheme.Accent, _position);
		ShellTheme.FillRounded(g, track, radius, trackColor);

		// Topuz: her iki uçta 3 px boşluk kalacak şekilde kayar.
		float inset = 3f;
		float knobSize = Height - inset * 2f;
		float travel = Width - knobSize - inset * 2f;
		float knobX = inset + travel * _position;
		Color knobColor = ShellTheme.Mix(ShellTheme.SwitchKnob, ShellTheme.AccentInk, _position);
		using (SolidBrush brush = new SolidBrush(knobColor))
		{
			g.FillEllipse(brush, knobX, inset, knobSize, knobSize);
		}

		if (Focused)
		{
			using Pen pen = new Pen(ShellTheme.Accent, 1f);
			RectangleF ring = new RectangleF(-1.5f, -1.5f, Width + 2f, Height + 2f);
			using var path = ShellTheme.RoundedRect(ring, ring.Height / 2f);
			if (path.PointCount > 0)
			{
				g.DrawPath(pen, path);
			}
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && _animator != null)
		{
			_animator.Tick -= OnAnimatorTick;
			_animator.Dispose();
			_animator = null;
		}
		base.Dispose(disposing);
	}
}
