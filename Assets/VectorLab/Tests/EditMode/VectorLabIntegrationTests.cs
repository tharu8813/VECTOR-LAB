using NUnit.Framework;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab.Tests
{
    // Unity Test Framework EditMode integration tests covering Unity MonoBehaviour lifecycles
    // and core game systems that the standalone .NET ResearchHarness cannot execute.
    public sealed class VectorLabIntegrationTests
    {
        [Test]
        public void RefinedSkinPreview_LifecycleCreateDisableDestroy_DoesNotThrow()
        {
            var go = new GameObject("VectorLabPreviewTest");
            try
            {
                var preview = go.AddComponent<RefinedSkinPreview>();
                Assert.IsNotNull(preview);
                go.SetActive(false);
                go.SetActive(true);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void DrivingCareer_And_JobController_RoundtripAndPayout()
        {
            var wallet = new TownWallet();
            int start = wallet.Account;
            var jobs = new DrivingJobController(2026);
            var origin = new TrafficVector(0, 0);

            jobs.RefreshOffers(origin, true);
            Assert.AreEqual(3, jobs.Offers.Count);

            var offer = jobs.Offers[0];
            Assert.IsTrue(jobs.StartOffer(offer, origin, 0f));
            Assert.IsTrue(jobs.Active);
            Assert.AreEqual(DrivingJobStage.Pickup, jobs.Stage);

            var pick = jobs.Step(0.1f, offer.PickupAt, 1.0f, false, wallet);
            Assert.IsTrue(pick.PickedUp);
            Assert.AreEqual(DrivingJobStage.Dropoff, jobs.Stage);

            var drop = jobs.Step(0.1f, offer.DropoffAt, 1.0f, false, wallet);
            Assert.IsTrue(drop.Completed);
            Assert.IsFalse(jobs.Active);
            Assert.Greater(wallet.Account, start);
            Assert.AreEqual(1, jobs.Career.JobsDone);

            string serialized = jobs.Career.Serialize(wallet);
            var restoredCareer = new DrivingCareer();
            var restoredWallet = new TownWallet();
            Assert.IsTrue(restoredCareer.LoadFrom(serialized, restoredWallet));
            Assert.AreEqual(1, restoredCareer.JobsDone);
            Assert.AreEqual(wallet.Account, restoredWallet.Account);
        }

        [Test]
        public void PhoneOs_FocusedHomeGrid_And_BankLedger_WorkTogether()
        {
            var phone = new PhoneOs();
            Assert.AreEqual(13, PhoneOs.InDock.Length + PhoneOs.OnHome.Length);
            phone.TakeOut();
            phone.Press(PhoneKey.Select);
            Assert.AreEqual(PhoneOs.Screen.Home, phone.Now);

            var wallet = new TownWallet();
            var ledger = new BankStatementLedger();
            ledger.Step(0, wallet, "Deposit", "Payment");
            ledger.TagNext("Fuel station");
            Assert.IsTrue(wallet.Pay(50000));
            ledger.Step(5, wallet, "Deposit", "Payment");

            Assert.AreEqual(1, ledger.Entries.Count);
            Assert.AreEqual("Fuel station", ledger.Entries[0].At);
            Assert.AreEqual(-50000, ledger.Entries[0].Won);
        }

        [Test]
        public void CarWorker_BeginFinishDispose_ShutsDownCleanly()
        {
            int counter = 0;
            using (var worker = new CarWorker())
            {
                worker.Begin(() => counter += 42);
                worker.Finish();
                Assert.AreEqual(42, counter);
            }
        }

        [Test]
        public void MenuText_HasKoreanAndEnglishForCoreKeys()
        {
            foreach (string key in new[] { "Wheel.Life", "Fuel.Pay", "FuelApproved", "Key.Brake" })
            {
                Assert.IsTrue(MenuText.Has(key), "Missing MenuText key: " + key);
                Assert.IsFalse(string.IsNullOrEmpty(MenuText.Get(key, true)));
                Assert.IsFalse(string.IsNullOrEmpty(MenuText.Get(key, false)));
            }
        }
    }
}
