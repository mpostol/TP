//____________________________________________________________________________________________________________________________________
//
//  Copyright (C) 2026, Mariusz Postol LODZ POLAND.
//
//  To be in touch join the community by pressing the `Watch` button and get started commenting using the discussion panel at
//
//  https://github.com/mpostol/TP/discussions/182
//
//  by introducing yourself and telling us what you do with this community.
//_____________________________________________________________________________________________________________________________________

using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace TP.ConcurrentProgramming.Fundamentals.Test
{
  [TestClass]
  public class AsynchronousBehaviorExamplesUnitTest
  {
    [TestClass]
    public class ProducerUnitTest
    {
      [TestMethod]
      public void TPAReadProductBufferAsyncTest()
      {
        long _counter = 0;
        using (Producer<IProduct> _producer = new Producer<IProduct>(new ProductFactory()))
        {
          List<IProduct> _products = new List<IProduct>();
          bool _ended = false;
          Task<IProduct>? _workToDo = _producer.TPAReadProductBufferAsync();
          while (!_ended)
          {
            switch (_workToDo.Status)
            {
              case TaskStatus.RanToCompletion:
                Assert.IsTrue(_workToDo.IsCompletedSuccessfully);
                IProduct _lastProduct = _workToDo.Result;
                Assert.IsNotNull(_lastProduct);
                _products.Add(_lastProduct);
                if (_products.Count == 3)
                  _ended = true;
                else
                  _workToDo = _producer.TPAReadProductBufferAsync();
                break;
              case TaskStatus.Faulted:
                Exception? ex = _workToDo.Exception;
                Assert.Fail($"The task is faulted. Exception: {_workToDo.Exception}");
                break;
              default:
                _counter++;
                if (_counter >= 100000000)
                  Assert.Fail($"The task did not complete successfully. Counter = {_counter}");
                break;
            }
          }
          if ((_workToDo is null) || (_workToDo.Status != TaskStatus.RanToCompletion))
            Assert.Fail("The task did not complete successfully.");
          Assert.HasCount(3, _products);
          Assert.IsGreaterThan(m_LowerBound, _counter, $"Counter = {_counter}");
        }
        Debug.WriteLine($"TPAReadProductBufferAsyncTest: Counter = {_counter}");
      }

      [TestMethod]
      public void EAPReadProductFromBufferAsyncTest()
      {

        long _counter = 0;
        using (Producer<IProduct> _producer = new Producer<IProduct>(new ProductFactory()))
        {
          List<IProduct> _products = new List<IProduct>(4);
          bool _iterationEnded = false;
          bool _inProgress = true;
          _producer.ReadProductFromBufferCompleted += (sender, args) =>
          {
            if (args.Result is null)
              Assert.Fail("The task did not complete successfully.");
            else
              _products.Add(args.Result);
            _inProgress = false;
            if (_products.Count == 3)
              _iterationEnded = true;
            else
              _inProgress = false;
          };
          _producer.EAPReadProductFromBufferAsync();
          while (!_iterationEnded)
          {
            if (_inProgress)
              if (_counter < 1000000000)
                _counter++;
              else
                Assert.Fail($"The task did not complete successfully. Counter = {_counter}");
            else
            {
              _inProgress = true;
              if (_products.Count < 3)
                _producer.EAPReadProductFromBufferAsync();
            }
          }
          Assert.HasCount(3, _products);
          Assert.IsGreaterThan(m_LowerBound, _counter, $"Counter = {_counter}");
        }
        Debug.WriteLine($"EAPReadProductFromBufferAsyncTest: Counter = {_counter}");
      }

      #region private instrumentation
      private class ProductFactory : IProductFactory<IProduct>
      {

        #region IProductFactory
        public IProduct Create()
        {
          return new Product();
        }
        #endregion

      }
      private interface IProduct { }
      private class Product : IProduct
      {
        public static int counter = 0;
        const string ProductName = "Generated Product";
        public Product() {
        counter++;
        }
      }
      private const int m_LowerBound = 10000;
      #endregion    
    }
  }
}