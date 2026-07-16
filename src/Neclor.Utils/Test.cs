using System.Numerics;

namespace Neclor.Utils.Generators;

using System;
using System.Numerics;

public interface IHaveNumber<TNumber> where TNumber : INumber<TNumber> {
	static virtual TNumber GetNumber() => TNumber.Zero;
}

public static class FooExtensions {
	extension<T, TNumber>(T) where T : IHaveNumber<TNumber> where TNumber : INumber<TNumber> {
		public static TNumber GetNumber() => T.GetNumber();
	}
}

public class IntProvider : IHaveNumber<int> { }

public class Base
{
	public static int Counter;

	public static int GetCounter() => Counter;

}
public class A : Base { }
public class B : A { }


public static class Program {
	public static void Main() {

		A.Counter++;
		B.GetCounter();

		int num = IntProvider.GetNumber<IntProvider, int>();
		Console.WriteLine(num);
	}
}
