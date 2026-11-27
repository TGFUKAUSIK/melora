using System;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Headphones;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Enumeration;
using Windows.Storage.Streams;

namespace Melora.Platform.M9;

public static class HeadphonesBattery
{
	private const string BatteryKey = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";

	public static async Task<HeadphoneDetails?> ReadAsync(string name, bool apple, CancellationToken cancel = default(CancellationToken))
	{
		bool flag = apple;
		HeadphoneDetails headphoneDetails = default(HeadphoneDetails);
		if (flag)
		{
			headphoneDetails = await AppleAdvert(TimeSpan.FromSeconds(6L), cancel);
			flag = (object)headphoneDetails != null;
		}
		if (flag)
		{
			return headphoneDetails;
		}
		try
		{
			foreach (DeviceInformation item in await DeviceInformation.FindAllAsync("", new global::_003C_003Ez__ReadOnlySingleElementList<string>("{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2"), DeviceInformationKind.Device).AsTask(cancel))
			{
				if (item.Properties.TryGetValue("{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2", out var value) && value is byte value2 && item.Name.Length > 2 && (name.Contains(item.Name, StringComparison.OrdinalIgnoreCase) || item.Name.Contains(name, StringComparison.OrdinalIgnoreCase)))
				{
					return new HeadphoneDetails(value2, null, null, null, null, null);
				}
			}
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			Log.Info("headphones: no battery property (" + ex.Message + ")");
		}
		return null;
	}

	private static async Task<HeadphoneDetails?> AppleAdvert(TimeSpan wait, CancellationToken cancel)
	{
		TaskCompletionSource<HeadphoneDetails?> found = new TaskCompletionSource<HeadphoneDetails>(TaskCreationOptions.RunContinuationsAsynchronously);
		BluetoothLEAdvertisementWatcher watcher = null;
		try
		{
			watcher = new BluetoothLEAdvertisementWatcher
			{
				ScanningMode = BluetoothLEScanningMode.Passive
			};
			watcher.Received += delegate(BluetoothLEAdvertisementWatcher _, BluetoothLEAdvertisementReceivedEventArgs e)
			{
				try
				{
					foreach (BluetoothLEManufacturerData item in e.Advertisement.GetManufacturerDataByCompanyId(76))
					{
						byte[] array = new byte[item.Data.Length];
						using (DataReader dataReader = DataReader.FromBuffer(item.Data))
						{
							dataReader.ReadBytes(array);
						}
						if (e.RawSignalStrengthInDBm > -60)
						{
							HeadphoneDetails headphoneDetails = AppleProximity.Parse(array);
							if ((object)headphoneDetails != null && headphoneDetails.Battery.HasValue)
							{
								found.TrySetResult(headphoneDetails);
							}
						}
					}
				}
				catch (Exception)
				{
				}
			};
			watcher.Start();
			using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
			timeout.CancelAfter(wait);
			using (timeout.Token.Register(delegate
			{
				found.TrySetResult(null);
			}))
			{
				return await found.Task;
			}
		}
		catch (Exception ex)
		{
			Log.Info("headphones: no Bluetooth LE (" + ex.Message + ")");
			return null;
		}
		finally
		{
			try
			{
				watcher?.Stop();
			}
			catch (Exception)
			{
			}
		}
	}
}
