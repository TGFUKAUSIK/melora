using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Island;
using Windows.ApplicationModel.Appointments;

namespace Melora.Platform.M9;

public static class CalendarSource
{
	public enum Access
	{
		Unknown,
		Granted,
		Denied
	}

	public static async Task<(Access access, IReadOnlyList<CalendarEvent> events)> DayAsync(DateTime day)
	{
		_ = 1;
		try
		{
			AppointmentStore appointmentStore = await AppointmentManager.RequestStoreAsync(AppointmentStoreAccessType.AllCalendarsReadOnly);
			if (appointmentStore == null)
			{
				return (access: Access.Denied, events: Array.Empty<CalendarEvent>());
			}
			return (access: Access.Granted, events: (from a in await appointmentStore.FindAppointmentsAsync(day.Date, TimeSpan.FromDays(1))
				orderby a.StartTime
				select new CalendarEvent(a.Subject, a.StartTime, a.AllDay, 689407u)).ToList());
		}
		catch (Exception ex)
		{
			Log.Info("calendar: no access (" + ex.GetType().Name + ")");
			return (access: Access.Denied, events: Array.Empty<CalendarEvent>());
		}
	}

	public static void OpenCalendar()
	{
		Shell("outlookcal:");
	}

	public static void Shell(string target)
	{
		try
		{
			Process.Start(new ProcessStartInfo(target)
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Log.Info("shell: " + target + ": " + ex.Message);
		}
	}
}
