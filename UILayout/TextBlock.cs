using System;
using System.Numerics;
using System.Text;

namespace UILayout
{
	public static class StringBuilderExtensions
	{
		static char[] numberBuffer = new char[16];  // Not thread safe - should find a better way

		public static StringBuilder AppendNumber(this StringBuilder stringBuilder, int number)
		{
			return stringBuilder.AppendNumber(number, 0);
		}

		public static StringBuilder AppendNumber(this StringBuilder stringBuilder, int number, int minDigits)
		{
			if(number < 0)
			{
				stringBuilder.Append('-');
				number = -number;
			}

			int index = 0;

			do
			{
				int digit = number % 10;
				numberBuffer[index] = (char)('0' + digit);
				number /= 10;
				++index;
			}
			while(number > 0 || index < minDigits);

			for(--index; index >= 0; --index)
			{
				stringBuilder.Append(numberBuffer[index]);
			}

			return stringBuilder;
		}
	}
	public struct TextParams
	{
		public float TextSize;
		public UIColor FillColor;
		public UIColor StrokeColor;
		public float StrokeThickness;
		public RectF ContentBounds;
		public RectF LayoutBounds;
		public Vector2 Origin;
	}

	public abstract class TextElement : UIElement
	{
		public string Text { get; set; } = string.Empty;
		public UIFont TextFont { get; set; }
		public int FontSize { get; set; } = 32;
		public UIColor FillColor { get; set; } = UIColor.White;
		public UIColor StrokeColor { get; set; } = UIColor.Black;
		public float StrokeThickness { get; set; } = 1.0f;
		public bool FitTextToParent { get; set; } = false;
		public bool Blinking { get; set; } = false;
		public HTextAlignment HTextAlignment { get; set; } = HTextAlignment.Left;
		public VTextAlignment VTextAlignment { get; set; } = VTextAlignment.Top;
		protected float RenderScale(float renderPointSize) => TextFont.IsMSDF
			? TextFont.MSDFFont.PointsToScale(renderPointSize, Layout.Current.ReferenceDPI, Layout.Current.UIScale)
			: renderPointSize;
		public TextElement()
		{
			Text = string.Empty;
			TextFont = Layout.Current.DefaultFont;
			FillColor = Layout.Current.DefaultForegroundColor;
		}

		protected override void GetContentSize(out float width, out float height)
		{
			if(FitTextToParent || string.IsNullOrEmpty(Text))
			{
				width = 0;
				height = 0;
				return;
			}
			float sizePx = RenderScale(FontSize);
			TextFont.MeasureString(Text, sizePx, out width, out height);
		}

		protected float ComputeRenderSize(float measuredWidth, float measuredHeight)
		{
			if(!FitTextToParent || measuredWidth <= 0 || measuredHeight <= 0)
				return FontSize;

			float boundsW = ContentBounds.Width;
			float boundsH = ContentBounds.Height;

			if(boundsW <= 0 || boundsH <= 0)
				return FontSize;

			float scaleX = boundsW / measuredWidth;
			float scaleY = boundsH / measuredHeight;
			return FontSize * Math.Min(scaleX, scaleY);
		}
		protected override void DrawContents()
		{
			base.DrawContents();

			float sizePx = RenderScale(FontSize);
			TextFont.MeasureString(Text, sizePx, out float textW, out float textH);

			if(FitTextToParent && textW > 0 && textH > 0
				&& ContentBounds.Width > 0 && ContentBounds.Height > 0)
			{
				float scaleX = ContentBounds.Width  / textW;
				float scaleY = ContentBounds.Height / textH;
				sizePx *= Math.Min(scaleX, scaleY);

				TextFont.MeasureString(Text, sizePx, out textW, out textH);
			}

			Layout.Current.GraphicsContext.DrawText(Text, TextFont, ContentBounds.X, ContentBounds.Y, new TextParams()
			{
				FillColor = FillColor,
				StrokeColor = StrokeColor,
				StrokeThickness = StrokeThickness,
				TextSize = sizePx,
				ContentBounds = ContentBounds,
				LayoutBounds = LayoutBounds,
				Origin = Alignment.GetOrigin(VTextAlignment, HTextAlignment)
			});
		}
	}

	public class TextBlock : TextElement
	{

		public TextBlock()
		{
		}

		public TextBlock(string text)
			: this()
		{
			Text = text;
		}

	}
}
