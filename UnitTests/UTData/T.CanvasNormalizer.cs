using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using NN.Data;

namespace UnitTests.UTData
{
    [TestClass]
    public class UT_CanvasNormalizer
    {
        private static readonly CanvasNormalizer Normalizer = new CanvasNormalizer();

        private static IReadOnlyList<StrokePoint>[] Strokes(params (double x, double y)[][] strokes) =>
            strokes.Select(s => (IReadOnlyList<StrokePoint>)s.Select(p => new StrokePoint(p.x, p.y)).ToArray()).ToArray();

        /// <summary>An "L": down then right — deliberately asymmetric.</summary>
        private static IReadOnlyList<StrokePoint>[] LShape(double x, double y, double size) =>
            Strokes(new[] { (x, y), (x, y + size), (x + size * 0.6, y + size) });

        private static (int minX, int minY, int maxX, int maxY) InkBox(byte[] img, byte threshold = 64)
        {
            int minX = 28, minY = 28, maxX = -1, maxY = -1;
            for (int y = 0; y < 28; y++)
                for (int x = 0; x < 28; x++)
                    if (img[y * 28 + x] >= threshold)
                    {
                        minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                        minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                    }
            return (minX, minY, maxX, maxY);
        }

        private static (double x, double y) Com(byte[] img) =>
            CanvasNormalizer.CentreOfMass(img.Select(b => b / 255.0).ToArray());


        [TestMethod]
        public void Empty_GivesBlankImage()
        {
            Assert.IsTrue(Normalizer.Normalize(Strokes()).All(b => b == 0));
            Assert.IsTrue(Normalizer.Normalize(Strokes(Array.Empty<(double, double)>())).All(b => b == 0));
        }

        [TestMethod]
        public void VerticalLine_BecomesTallAndNarrow()
        {
            // A "1": the longer side goes to 20 px, the aspect ratio is kept.
            byte[] img = Normalizer.Normalize(Strokes(new[] { (0.5, 0.1), (0.5, 0.9) }));
            var box = InkBox(img);

            int height = box.maxY - box.minY + 1;
            int width = box.maxX - box.minX + 1;
            Assert.IsTrue(height >= 20 && height <= 23, $"height {height}");
            Assert.IsTrue(width <= 4, $"width {width}");
        }

        [TestMethod]
        public void CentreOfMass_LandsInTheMiddle()
        {
            // Drawn in the top-left corner of the canvas
            byte[] img = Normalizer.Normalize(LShape(0.05, 0.05, 0.4));
            var (x, y) = Com(img);

            Assert.AreEqual(14.0, x, 0.5, "x");
            Assert.AreEqual(14.0, y, 0.5, "y");
        }

        [TestMethod]
        public void PositionAndSize_DoNotMatter()
        {
            byte[] small = Normalizer.Normalize(LShape(0.05, 0.10, 0.3));
            byte[] big = Normalizer.Normalize(LShape(0.20, 0.15, 0.7));

            int maxDiff = small.Zip(big, (a, b) => Math.Abs(a - b)).Max();
            Assert.IsTrue(maxDiff <= 2, $"max pixel difference {maxDiff}");
        }

        [TestMethod]
        public void TinyMark_StaysTiny()
        {
            // a 3%-of-canvas tick must not be blown up to a 20 px stroke
            byte[] img = Normalizer.Normalize(Strokes(new[] { (0.5, 0.5), (0.5, 0.53) }));
            var box = InkBox(img);

            Assert.IsTrue(box.maxY - box.minY + 1 <= 6, $"height {box.maxY - box.minY + 1}");
        }

        [TestMethod]
        public void Raw_KeepsPosition()
        {
            // a short stroke in the top-left corner stays there
            byte[] img = Normalizer.Normalize(Strokes(new[] { (0.1, 0.1), (0.1, 0.2) }), raw: true);
            var (x, y) = Com(img);

            Assert.IsTrue(x < 5 && y < 7, $"centre of mass ({x:F1}, {y:F1})");
        }
    }
}
