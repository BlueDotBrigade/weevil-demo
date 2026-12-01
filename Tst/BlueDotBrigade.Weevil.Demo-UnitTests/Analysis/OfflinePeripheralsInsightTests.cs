namespace BlueDotBrigade.Weevil.Demo.Analysis
{
	using FluentAssertions;
	using Microsoft.VisualStudio.TestTools.UnitTesting;

	[TestClass]
	public class OfflinePeripheralsInsightTests
	{
		[TestMethod]
		public void GivenDroidLog_WhenRefreshed_ThenThreeOfflinePeripheralsNeedAttention()
		{
			var insight = new OfflinePeripheralsInsight();

			insight.Refresh(TestData.ReadDroidLog());

			insight.MetricValue.Should().Be("3");
			insight.MetricUnit.Should().Be("Σ");
			insight.IsAttentionRequired.Should().BeTrue();
			insight.RelatedLineNumbers.Should().Equal(247, 255, 269);
			insight.Details.Should().Be("Offline: buzz saw, Fusioncutter, Holoprojector.");
		}

		[TestMethod]
		public void GivenAPeripheralFoundOfflineThenOnline_WhenRefreshed_ThenItIsNotOffline()
		{
			var insight = new OfflinePeripheralsInsight();

			insight.Refresh(TestData.Records(
				"[Core] Peripheral detected. Type=`buzz saw`, S/N=IA-1A963F95, Status=Offline",
				"[Core] Peripheral detected. Type=`buzz saw`, S/N=IA-1A963F95, Status=Online"));

			insight.MetricValue.Should().Be("0");
			insight.IsAttentionRequired.Should().BeFalse();
			insight.RelatedLineNumbers.Should().BeEmpty();
		}

		[TestMethod]
		[DataRow("Peripheral detected. Type=`Holoprojector`, S/N=IA-12735813, Status=Offline ", "Holoprojector", true)]
		[DataRow("Peripheral detected. Type=`SCOMP Link`, S/N=IA-80C56868, Status=Standby ", "SCOMP Link", false)]
		[DataRow("Peripheral detected. Type=`Holonet Communicator`, S/N=IA-1073R037, Address=2024:0db8", "Holonet Communicator", false)]
		[DataRow("Peripheral detected. Type=`Sensor`, Status=OfflineSoon", "Sensor", false)]
		public void GivenAReport_WhenRead_ThenThePeripheralAndWhetherItIsOfflineAreFound(string content, string expectedPeripheral, bool expectedOffline)
		{
			OfflinePeripheralsInsight.TryReadReport(content, out var peripheral, out var isOffline).Should().BeTrue();

			peripheral.Should().Be(expectedPeripheral);
			isOffline.Should().Be(expectedOffline);
		}

		[TestMethod]
		[DataRow("Memory block analysis complete. Status=Offline")]
		[DataRow("Peripheral detected. S/N=IA-1, Status=Offline")]
		public void GivenAnotherRecord_WhenRead_ThenItIsNotAReport(string content)
		{
			OfflinePeripheralsInsight.TryReadReport(content, out _, out _).Should().BeFalse();
		}
	}
}
