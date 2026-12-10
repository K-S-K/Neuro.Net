using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using NN.Data;

namespace UnitTests.UTData
{
    [TestClass]
    public class UT_Data
    {
        #region -> IDX reader
        private static byte[] BigEndian(int v) =>
            new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };

        private static MemoryStream Idx(params byte[][] parts) =>
            new MemoryStream(parts.SelectMany(p => p).ToArray());

        [TestMethod]
        public void Idx_ReadsImages()
        {
            // 2 images of 2x3
            using MemoryStream ms = Idx(BigEndian(2051), BigEndian(2), BigEndian(2), BigEndian(3),
                new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 });

            byte[][] images = IdxReader.ReadImages(ms, out int rows, out int cols);

            Assert.AreEqual(2, rows);
            Assert.AreEqual(3, cols);
            Assert.AreEqual(2, images.Length);
            CollectionAssert.AreEqual(new byte[] { 7, 8, 9, 10, 11, 12 }, images[1]);
        }

        [TestMethod]
        public void Idx_ReadsLabels()
        {
            using MemoryStream ms = Idx(BigEndian(2049), BigEndian(3), new byte[] { 7, 0, 9 });
            CollectionAssert.AreEqual(new byte[] { 7, 0, 9 }, IdxReader.ReadLabels(ms));
        }

        [TestMethod]
        public void Idx_RejectsWrongMagic()
        {
            using MemoryStream ms = Idx(BigEndian(2049), BigEndian(1), BigEndian(1), BigEndian(1), new byte[] { 0 });
            Assert.ThrowsExactly<InvalidDataException>(() => IdxReader.ReadImages(ms, out _, out _));
        }

        [TestMethod]
        public void Idx_RejectsTruncatedFile()
        {
            using MemoryStream ms = Idx(BigEndian(2049), BigEndian(5), new byte[] { 1, 2 });
            Assert.ThrowsExactly<InvalidDataException>(() => IdxReader.ReadLabels(ms));
        }
        #endregion


        #region -> Downsampler
        [TestMethod]
        public void Downsample_UniformStaysUniform()
        {
            double[] src = Enumerable.Repeat(0.7, 28 * 28).ToArray();
            double[] dst = new double[16 * 16];

            Downsampler.Resize(src, 28, 28, dst, 16, 16);

            foreach (double v in dst)
                Assert.AreEqual(0.7, v, 1e-12);
        }

        [TestMethod]
        public void Downsample_PreservesTotalInk()
        {
            Random rnd = new Random(3);
            double[] src = Enumerable.Range(0, 28 * 28).Select(_ => rnd.NextDouble()).ToArray();
            double[] dst = new double[16 * 16];

            Downsampler.Resize(src, 28, 28, dst, 16, 16);

            // Each target cell averages 1.75² source pixels, so sums differ by that area ratio.
            double ratio = (28.0 * 28.0) / (16.0 * 16.0);
            Assert.AreEqual(src.Sum(), dst.Sum() * ratio, 1e-9);
        }

        [TestMethod]
        public void Downsample_KnownPattern()
        {
            // 4x4 → 2x2: plain 2x2 block averages
            double[] src =
            {
                1, 1, 0, 0,
                1, 1, 0, 0,
                0, 0, 0, 1,
                0, 0, 1, 1,
            };
            double[] dst = new double[4];

            Downsampler.Resize(src, 4, 4, dst, 2, 2);

            CollectionAssert.AreEqual(new[] { 1.0, 0.0, 0.0, 0.75 }, dst);
        }

        [TestMethod]
        public void Downsample_ThinLineIsNotLost()
        {
            // A 1-px vertical line at x = 13 of 28 must leave ink in the 16x16 result.
            double[] src = new double[28 * 28];
            for (int y = 0; y < 28; y++) src[y * 28 + 13] = 1.0;
            double[] dst = new double[16 * 16];

            Downsampler.Resize(src, 28, 28, dst, 16, 16);

            // x = 13 maps to 13 / 1.75 = 7.43 → cell 7
            for (int y = 0; y < 16; y++)
                Assert.IsTrue(dst[y * 16 + 7] > 0.5, $"row {y}: {dst[y * 16 + 7]}");
        }
        #endregion


        #region -> Preprocessor
        [TestMethod]
        public void Preprocess_ScalesTo001And1()
        {
            byte[] pixels = new byte[28 * 28];
            pixels[0] = 255;

            Preprocessor pre = new Preprocessor(28);
            double[] input = new double[pre.InputSize];
            pre.Apply(pixels, input);

            Assert.AreEqual(1.0, input[0], 1e-12);
            Assert.AreEqual(0.01, input[1], 1e-12);
        }

        [TestMethod]
        public void Preprocess_16HasRightSizeAndRange()
        {
            Random rnd = new Random(9);
            byte[] pixels = new byte[28 * 28];
            rnd.NextBytes(pixels);

            Preprocessor pre = new Preprocessor(16);
            double[] input = new double[pre.InputSize];
            pre.Apply(pixels, input);

            Assert.AreEqual(256, pre.InputSize);
            Assert.IsTrue(input.All(v => v >= 0.01 - 1e-12 && v <= 1.0 + 1e-12));
        }
        #endregion


        #region -> Stroke rasterizer
        [TestMethod]
        public void Rasterizer_HorizontalLine()
        {
            StrokePoint[] line = { new(2, 5.5), new(10, 5.5) };
            double[] ink = StrokeRasterizer.Render(new[] { line }, 12, 12, penRadius: 1.0);

            Assert.AreEqual(1.0, ink[5 * 12 + 6], 1e-12, "on the line: full ink");
            Assert.AreEqual(0.0, ink[9 * 12 + 6], 1e-12, "far below: no ink");
            Assert.AreEqual(0.0, ink[5 * 12 + 0], 1e-12, "beyond the end: no ink");
        }

        [TestMethod]
        public void Rasterizer_SinglePointIsADot()
        {
            StrokePoint[] dot = { new(5.5, 5.5) };
            double[] ink = StrokeRasterizer.Render(new[] { dot }, 12, 12, penRadius: 1.0);

            Assert.AreEqual(1.0, ink[5 * 12 + 5], 1e-12);
            Assert.IsTrue(ink.Count(v => v > 0) < 15, "a dot stays small");
        }
        #endregion


        #region -> None generator
        [TestMethod]
        public void None_SameSeedSameImages()
        {
            var a = NoneGenerator.Generate(50, seed: 5);
            var b = NoneGenerator.Generate(50, seed: 5);
            var c = NoneGenerator.Generate(50, seed: 6);

            for (int i = 0; i < 50; i++)
                CollectionAssert.AreEqual(a[i].Pixels, b[i].Pixels);

            Assert.IsTrue(Enumerable.Range(0, 50).Any(i => !a[i].Pixels.SequenceEqual(c[i].Pixels)));
        }

        [TestMethod]
        public void None_CountAndLabel()
        {
            var set = NoneGenerator.Generate(100, seed: 1);

            Assert.AreEqual(100, set.Count);
            Assert.IsTrue(set.All(s => s.Label == DigitClasses.None));
            Assert.IsTrue(set.All(s => s.Pixels.Length == 28 * 28));
        }

        [TestMethod]
        public void None_ScribblesHaveAtLeastThreeStrokes()
        {
            Random rnd = new Random(2);
            for (int i = 0; i < 200; i++)
            {
                byte[] img = NoneGenerator.GenerateOne(NoneGenerator.Kind.Scribble, rnd, out int strokes);
                Assert.IsTrue(strokes >= 3 && strokes <= 6, $"scribble {i}: {strokes} strokes");
                Assert.IsTrue(img.Any(p => p > 0), $"scribble {i} is empty");
            }
        }
        #endregion
    }
}
