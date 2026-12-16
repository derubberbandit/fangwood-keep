using System.Collections;
using Fangwood.Monsters;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Fangwood.Tests
{
    public class MonsterArtTests
    {
        [UnityTest]
        public IEnumerator RoomMonstersAnimateAndReturnToTheirOwnIdleSprite()
        {
            yield return SceneManager.LoadSceneAsync("TestRoom");
            yield return null;
            Assert.GreaterOrEqual(MonsterHealth.Living.Count, 4);
            foreach (var m in MonsterHealth.Living)
            {
                var d = m.definition;
                foreach (var sprite in new[] { d.sprite, d.stepLeft, d.stepRight, d.attackPose })
                {
                    Assert.IsNotNull(sprite, m.name);
                    Assert.AreEqual(0, sprite.pivot.y, 0.01f);
                    Assert.AreEqual(d.spriteHeight, sprite.bounds.size.y, 0.01f);
                }
                m.GetComponentInChildren<MonsterVisual>().PlayAttack();
            }
            yield return null;
            foreach (var m in MonsterHealth.Living)
                Assert.AreSame(m.definition.attackPose, m.GetComponentInChildren<SpriteRenderer>().sprite);
            yield return new WaitForSeconds(0.3f);
            foreach (var m in MonsterHealth.Living)
                Assert.AreSame(m.definition.sprite, m.GetComponentInChildren<SpriteRenderer>().sprite);
        }
    }
}
