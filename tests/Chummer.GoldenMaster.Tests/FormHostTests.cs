using System;
using System.Threading;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Without the FormPrint trait: the host's own behaviour runs in every job.
	[Collection(AppHost.Collection)]
	public class FormHostTests
	{
		// Short: a dialog the host cannot dismiss fails here instead of after a minute.
		private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

		// Every button set the application passes to MessageBox.Show.
		[Theory]
		[InlineData(MessageBoxButtons.OK, DialogResult.OK)]
		[InlineData(MessageBoxButtons.YesNo, DialogResult.No)]
		[InlineData(MessageBoxButtons.YesNoCancel, DialogResult.Cancel)]
		public void MessageBoxIsDismissed(MessageBoxButtons buttons, DialogResult expected)
		{
			FormHost.Result result = new FormHost(Timeout).Run("MessageBox " + buttons,
				run => MessageBox.Show("Body", "Probe " + buttons, buttons).ToString());

			Assert.Null(result.Error);
			Assert.Equal(expected.ToString(), result.Output);
			Assert.Equal(new[] { "Probe " + buttons }, result.DialogTitles);
		}

		[Fact]
		public void ModalFormIsClosed()
		{
			FormHost.Result result = new FormHost(Timeout).Run("modal form", run =>
			{
				using (Form dialog = new Form { Text = "Probe form" })
					return dialog.ShowDialog().ToString();
			});

			Assert.Null(result.Error);
			Assert.Equal(DialogResult.Cancel.ToString(), result.Output);
			Assert.Equal(new[] { "Probe form" }, result.DialogTitles);
		}

		[Fact]
		public void HandlerExceptionIsRecorded()
		{
			FormHost.Result result = new FormHost(Timeout).Run("throwing handler", run =>
			{
				using (Form form = new QuietForm { Opacity = 0, ShowInTaskbar = false })
				{
					run.OwnForm = form;
					form.Load += (sender, e) => { throw new FormatException("probe"); };
					form.Show();
					Application.DoEvents();
					return "shown";
				}
			});

			Assert.IsType<FormatException>(result.Error);
		}

		private sealed class QuietForm : Form
		{
			protected override bool ShowWithoutActivation => true;
		}

		[Fact]
		public void TimeoutRefusesEveryLaterRun()
		{
			FormHost host = new FormHost(TimeSpan.FromMilliseconds(200));
			using (ManualResetEvent release = new ManualResetEvent(false))
			{
				try
				{
					Assert.Throws<TimeoutException>(() => host.Run("stuck", run =>
					{
						release.WaitOne();
						return null;
					}));
					InvalidOperationException refused = Assert.Throws<InvalidOperationException>(
						() => host.Run("next", run => "ran"));
					Assert.Contains("stuck", refused.Message);
				}
				finally
				{
					release.Set();
				}
			}
		}
	}
}
