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
        using (Producer<IProduct> _producer = new Producer<IProduct>(new ProductFactory()))
        {
          List<IProduct> _products = new List<IProduct>();
          long _counter = 0;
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
                break;
              case TaskStatus.Faulted:
                Exception? ex = _workToDo.Exception;
                Assert.Fail($"The task is faulted. Exception: {_workToDo.Exception}");
                break;
              default:
                _counter++;
                if (_counter >= 1000000)
                  Assert.Fail($"The task did not complete successfully. Counter = {_counter}");
                break;
            }
          }
          if ((_workToDo is null) || (_workToDo.Status != TaskStatus.RanToCompletion))
            Assert.Fail("The task did not complete successfully.");
          Assert.HasCount(3, _products);
          Assert.IsGreaterThan(m_LowerBound, _counter, $"Counter = {_counter}");
        }
      }

      //[TestMethod]
      //public void APMReadProductFromBuffer()
      //{
      //  using (Producer<TestingClass> _producer = new Producer<TestingClass>(new ProductFactory()))
      //  {
      //    List<TestingClass> _products = new List<TestingClass>();
      //    long _counter = 0;
      //    for (int i = 0; i < 3; i++)
      //    {
      //      bool _ended = false;
      //      IAsyncResult asyncResult = _producer.BeginReadProductFromBuffer(x => _ended = true, null);
      //      while (!_ended)
      //        _counter++;
      //      _products.Add(_producer.EndReadProductFromBuffer(asyncResult));
      //    }
      //    Assert.AreEqual<int>(3, _products.Count);
      //    Assert.IsTrue(_counter > 1000000);
      //  }
      //}

      [TestMethod]
      public void EAPReadProductFromBufferAsyncTest()
      {
        using (Producer<IProduct> _producer = new Producer<IProduct>(new ProductFactory()))
        {
          List<IProduct> _products = new();
          bool _ended = false;
          long _counter = 0;
          _producer.ReadProductFromBufferCompleted += (sender, args) =>
          {
            _products.Add(args.Result);
            if (_products.Count == 3) _ended = true;
          };
          _producer.EAPReadProductFromBufferAsync();
          while (!_ended)
            _counter++;
          Assert.IsTrue(_counter > m_LowerBound, $"Counter = {_counter}");
        }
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
        const string ProductName = "Generated Product";
      }
      private const int m_LowerBound = 10000;
      #endregion    
    }
  }
}