using DotAndGame.Shared.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace DotAndGame.Graphics
{
    public class GameFieldDrawable : IDrawable
    {
        public List<GamePoint> Points { get; } = new();

        public void Draw(
            ICanvas canvas,
            RectF dirtyRect)
        {
            canvas.FillColor = Colors.White;

            canvas.FillRectangle(dirtyRect);

            canvas.FillColor = Colors.Black;

            foreach (GamePoint point in Points)
            {
                float x = point.X * dirtyRect.Width;

                float y = point.Y * dirtyRect.Height;

                canvas.FillCircle(
                    x,
                    y,
                    5);
            }
        }
    }

}
