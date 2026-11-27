using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;

namespace Melora.Updates;

public static class UpdateFailure
{
	public static bool NoFeed(Exception e)
	{
		Stack<Exception> stack = new Stack<Exception>();
		stack.Push(e);
		int num = 0;
		while (stack.Count > 0 && num < 32)
		{
			Exception ex = stack.Pop();
			if ((ex is HttpRequestException { StatusCode: { } statusCode } && (statusCode == HttpStatusCode.NotFound || statusCode == HttpStatusCode.Gone)) ? true : false)
			{
				return true;
			}
			if (ex is AggregateException ex3)
			{
				foreach (Exception innerException2 in ex3.InnerExceptions)
				{
					stack.Push(innerException2);
				}
			}
			else
			{
				Exception innerException = ex.InnerException;
				if (innerException != null)
				{
					stack.Push(innerException);
				}
			}
			num++;
		}
		return false;
	}
}
