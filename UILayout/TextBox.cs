using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace UILayout
{
	public class TextBox : TextElement
	{
		public int InsertPosition { get; private set; } = 0;
		public Action EnterAction { get; set; } = null;

		List<char> text = new();
		int startDrawChar = 0;
		int endDrawChar = 0;
		RectF cursorRect;
		float blinkSecs = 0;
		int maxSize;

		public TextBox(int maxSize)
		{
			this.maxSize = maxSize;

			TextFont = Layout.Current.DefaultFont;
			FillColor = Layout.Current.DefaultForegroundColor;
			FitTextToParent = true;
		}

		public string GetText()
		{
			return Text = new string(text.ToArray());
		}

		public void SetText(string text)
		{
			if(string.IsNullOrEmpty(text))
			{
				this.text.Clear();

				startDrawChar = 0;
				endDrawChar = 0;
				InsertPosition = 0;
			}
			else
			{
				this.text = new List<char>(text);

				startDrawChar = 0;
				endDrawChar = this.text.Count - 1;
				InsertPosition = endDrawChar + 1;
			}

			if(LayoutBounds.Width > 0)
				UpdateCursor();
		}

		public ReadOnlySpan<char> GetTextSpan()
		{
			return CollectionsMarshal.AsSpan<char>(text);
		}

		public override void Focus()
		{
			base.Focus();
			blinkSecs = 0;
		}

		protected override void GetContentSize(out float width, out float height)
		{
			TextFont.MeasureString(GetText(), 1.0f, out width, out height);

			width = 0;
			height = TextFont.TextHeight;
		}

		public override void UpdateContentLayout()
		{
			base.UpdateContentLayout();

			UpdateCursor();
		}

		float GetVisibleTextWidth()
		{
			if(startDrawChar >= endDrawChar)
				return 0f;

			var visibleSpan = CollectionsMarshal.AsSpan(text).Slice(startDrawChar, endDrawChar - startDrawChar);
			TextFont.MeasureString(visibleSpan, 1.0f, out float width, out _);
			return width;
		}

		void AddChar(char c)
		{
			text.Insert(InsertPosition, c);
			InsertPosition++;
			endDrawChar++;

			UpdateCursor();
		}

		void RemoveChar()
		{
			if(InsertPosition > 0)
			{
				text.RemoveAt(InsertPosition - 1);
				InsertPosition--;
				endDrawChar--;
			}

			UpdateCursor();
		}


		void UpdateCursor()
		{
			startDrawChar = InsertPosition;

			while(startDrawChar > 0)
			{
				startDrawChar--;

				var candidate = CollectionsMarshal.AsSpan(text).Slice(startDrawChar, InsertPosition - startDrawChar);
				TextFont.MeasureString(candidate, 1.0f, out float w, out _);

				if(w >= ContentBounds.Width)
				{
					startDrawChar++;
					break;
				}
			}

			endDrawChar = InsertPosition;

			while(endDrawChar < text.Count)
			{
				endDrawChar++;

				var candidate = CollectionsMarshal.AsSpan(text).Slice(startDrawChar, endDrawChar - startDrawChar);
				TextFont.MeasureString(candidate, FontSize, out float w, out _);

				if(w >= ContentBounds.Width)
				{
					endDrawChar--;
					break;
				}
			}

			float cursorX = 0;
			if(InsertPosition > startDrawChar)
			{
				var beforeCursor = CollectionsMarshal.AsSpan(text).Slice(startDrawChar, InsertPosition - startDrawChar);
				TextFont.MeasureString(beforeCursor, 1.0f, out cursorX, out _);
			}

			cursorRect.X = ContentBounds.X + cursorX + 1;
			cursorRect.Y = ContentBounds.Y + 2;
			cursorRect.Width = Math.Max(1, TextFont.TextHeight / 12.0f);
			cursorRect.Height = ContentBounds.Height - 4;
		}

		int FindInsertPosition(float relativeX)
		{
			if(text.Count == 0)
				return 0;

			float width;
			float height;

			InsertPosition = startDrawChar;

			do
			{
				TextFont.MeasureString(GetText(), 1.0f, out width, out height);

				if(width > relativeX)
				{
					break;
				}

				InsertPosition++;
			}
			while(InsertPosition < endDrawChar);

			UpdateCursor();

			return InsertPosition;
		}

		public override bool HandleTextInput(char c)
		{
			if(!IsFocused)
				return false;

			blinkSecs = 0;

			if(text.Count < maxSize)
			{
				if(TextFont.HasGlyph(c))
				{
					AddChar(c);
				}
			}

			return true;
		}

		public override void HandleInput(InputManager inputManager)
		{
			if(!IsFocused)
			{
				base.HandleInput(inputManager);

				return;
			}

			if(inputManager.WasPressed("LeftArrow"))
			{
				if(InsertPosition > 0)
				{
					InsertPosition--;

					UpdateCursor();
				}
			}
			else if(inputManager.WasPressed("RightArrow"))
			{
				if(InsertPosition < text.Count)
				{
					InsertPosition++;

					UpdateCursor();
				}
			}
			else if(inputManager.WasPressed("Backspace"))
			{
				if(InsertPosition > 0)
				{
					RemoveChar();
				}
			}
			else if(inputManager.WasPressed("Enter"))
			{
				if(EnterAction != null)
					EnterAction();

				Unfocus();
			}
		}

		public override bool HandleTouch(in Touch touch)
		{
			if(touch.TouchState == ETouchState.Pressed)
			{
				Focus();

				InsertPosition = FindInsertPosition(touch.Position.X - ContentBounds.X);

				return true;
			}

			return base.HandleTouch(touch);
		}

		protected override void DrawContents()
		{

			var visibleSpan = CollectionsMarshal.AsSpan(text).Slice(startDrawChar, endDrawChar - startDrawChar);
			float sizePx = RenderScale(FontSize);
			TextFont.MeasureString(visibleSpan, sizePx, out float textW, out float textH);

			if(FitTextToParent && textW > 0 && textH > 0
				&& ContentBounds.Width > 0 && ContentBounds.Height > 0)
			{
				float scaleX = ContentBounds.Width  / textW;
				float scaleY = ContentBounds.Height / textH;
				sizePx *= Math.Min(scaleX, scaleY);
				TextFont.MeasureString(visibleSpan, sizePx, out textW, out textH);
			}


			Layout.Current.GraphicsContext.DrawRect(ContentBounds, UIColor.White);

			Layout.Current.GraphicsContext.DrawText(visibleSpan.ToString(), TextFont, ContentBounds.X, ContentBounds.Y, new TextParams
			{
				FillColor = FillColor,
				StrokeColor = StrokeColor,
				StrokeThickness = StrokeThickness,
				ContentBounds = new RectF(contentBounds.X, contentBounds.Y, textW, textH),
				LayoutBounds = LayoutBounds,
				TextSize = sizePx
			});

			if(IsFocused)
			{
				blinkSecs += Layout.Current.SecondsElapsed;

				int blink = (int)(blinkSecs * 2);

				if((blink % 2) == 0)
				{
					Layout.Current.GraphicsContext.DrawRectangle(cursorRect, FillColor);
				}
			}
		}
	}
}
