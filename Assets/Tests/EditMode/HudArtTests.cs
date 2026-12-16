using Fangwood.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fangwood.Tests
{
    public class HudArtTests
    {
        [Test]
        public void PortraitIsStableForTheSameMember()
        {
            var a = PortraitArt.PortraitPixels("Aldric", "class.fighter");
            var b = PortraitArt.PortraitPixels("Aldric", "class.fighter");
            Assert.AreEqual(PortraitArt.Width * PortraitArt.Height, a.Length);
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void DifferentMembersGetDifferentPortraits()
        {
            var a = PortraitArt.PortraitPixels("Aldric", "class.fighter");
            var b = PortraitArt.PortraitPixels("Oriel", "class.mage");
            CollectionAssert.AreNotEqual(a, b);
        }

        [Test]
        public void PortraitIsOvalMasked()
        {
            var px = PortraitArt.PortraitPixels("Maren", "class.cleric");
            Assert.AreEqual(0, px[0].a, "corner is transparent");
            Assert.AreEqual(255, px[PortraitArt.Height / 2 * PortraitArt.Width + PortraitArt.Width / 2].a, "centre is opaque");
        }

        [Test]
        public void MinimapGridMapsWorldToUv()
        {
            var bounds = new Bounds(Vector3.zero, new Vector3(30, 4, 30));
            var grid = MinimapGrid.Around(bounds, 0.5f, 2);
            Assert.AreEqual(64, grid.width);
            Assert.AreEqual(64, grid.height);
            var centre = grid.WorldToUv(Vector3.zero);
            Assert.AreEqual(0.5f, centre.x, 1e-4f);
            Assert.AreEqual(0.5f, centre.y, 1e-4f);
            var corner = grid.WorldToUv(new Vector3(-16, 0, -16)); // the grid's lower-left corner (15 m + 2 border cells)
            Assert.AreEqual(0f, corner.x, 1e-4f);
            Assert.AreEqual(0f, corner.y, 1e-4f);
            var cell = grid.CellCenter(0, 0, 1f);
            Assert.AreEqual(new Vector3(-15.75f, 1f, -15.75f), cell);
        }
    }
}
