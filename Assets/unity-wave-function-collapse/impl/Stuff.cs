/*
The MIT License(MIT)
Copyright(c) mxgmn 2016.
Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
The software is provided "as is", without warranty of any kind, express or implied, including but not limited to the warranties of merchantability, fitness for a particular purpose and noninfringement. In no event shall the authors or copyright holders be liable for any claim, damages or other liability, whether in an action of contract, tort or otherwise, arising from, out of or in connection with the software or the use or other dealings in the software.
*/

using System;
using System.Xml;
using System.Linq;
using System.ComponentModel;
using System.Collections.Generic;
using System.Globalization;

static class Stuff
{
	public static int Random(this double[] a, double r)
	{
		double sum = a.Sum();

		if (sum == 0)
		{
			for (int j = 0; j < a.Count(); j++) a[j] = 1;
			sum = a.Sum();
		}

		for (int j = 0; j < a.Count(); j++) a[j] /= sum;

		int i = 0;
		double x = 0;

		while (i < a.Count())
		{
			x += a[i];
			if (r <= x) return i;
			i++;
		}

		return 0;
	}

	public static long Power(int a, int n)
	{
		long product = 1;
		for (int i = 0; i < n; i++) product *= a;
		return product;
	}

	public static T Get<T>(this XmlNode node, string attribute, T defaultT = default(T))
	{
		string s = ((XmlElement)node).GetAttribute(attribute);
		if (s == "") return defaultT;
		
		// For numeric types, use InvariantCulture to avoid locale issues
		if (typeof(T) == typeof(float) || typeof(T) == typeof(float?))
		{
			if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float result))
				return (T)(object)result;
			// Fallback to current culture if invariant fails
			if (float.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out float resultCurrent))
				return (T)(object)resultCurrent;
		}
		else if (typeof(T) == typeof(double) || typeof(T) == typeof(double?))
		{
			if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double result))
				return (T)(object)result;
			if (double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out double resultCurrent))
				return (T)(object)resultCurrent;
		}
		else if (typeof(T) == typeof(decimal) || typeof(T) == typeof(decimal?))
		{
			if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal result))
				return (T)(object)result;
			if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal resultCurrent))
				return (T)(object)resultCurrent;
		}
		
		// For other types, use the default converter but try to provide InvariantCulture context if possible
		var converter = TypeDescriptor.GetConverter(typeof(T));
		try
		{
			// Try with InvariantCulture first for number types
			if (converter.CanConvertFrom(typeof(string)))
			{
				// Use ConvertFrom with InvariantCulture if the converter supports it
				return (T)converter.ConvertFrom(null, CultureInfo.InvariantCulture, s);
			}
		}
		catch
		{
			// Fall back to default conversion
		}
		
		return (T)converter.ConvertFromString(s);
	}

	public static T[] SubArray<T>(this T[] data, int index, int length)
	{
	    T[] result = new T[length];
	    Array.Copy(data, index, result, 0, length);
	    return result;
	}
}