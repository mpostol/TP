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
        using (ProductsBuffer<IProduct> _buffer = new ProductsBuffer<IProduct>(new ProductFactory()))
        {
          List<IProduct> _products = new List<IProduct>();
          bool _iterationEnded = false;
          Task<IProduct>? _workToDo = _buffer.TPAReadProductBufferAsync();
          while (!_iterationEnded)
          {
            switch (_workToDo.Status)
            {
              case TaskStatus.RanToCompletion:
                Assert.IsTrue(_workToDo.IsCompletedSuccessfully);
                IProduct _lastProduct = _workToDo.Result;
                // Thread.Sleep(3000); // Wait for the producer to generate a new product before reading the buffer again.
                Assert.IsNotNull(_lastProduct);
                _products.Add(_lastProduct);
                if (_products.Count == 3)
                  _iterationEnded = true;
                else
                  _workToDo = _buffer.TPAReadProductBufferAsync();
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
          Assert.IsExactInstanceOfType(_products[0], typeof(Product));
          Assert.IsExactInstanceOfType(_products[1], typeof(Product));
          Assert.IsExactInstanceOfType(_products[2], typeof(Product));
          bool _bufferConsistent = false;
          _buffer.IsConsitent(obj => _bufferConsistent = obj);
          Assert.IsTrue(_bufferConsistent, "Buffer is not consistent");
          Assert.IsGreaterThan(m_LowerBound, _counter, $"Counter = {_counter}");
        }
        Debug.WriteLine($"Empty cycles = {_counter}");
      }

      [TestMethod]
      public void EAPReadProductFromBufferAsyncTest()
      {
        long _counter = 0;
        using (ProductsBuffer<IProduct> _buffer = new ProductsBuffer<IProduct>(new ProductFactory()))
        {
          List<IProduct> _products = new List<IProduct>();
          bool _iteration = true;
          bool _inProgress = false;
          _buffer.ReadProductFromBufferCompleted += (sender, args) =>
          {
            if (args.Result.GetType() != typeof(Product))
              Assert.Fail("Returned type is not expected");
            else
              _products.Add(args.Result);
            if (_products.Count == 3)
              _iteration = false;
            else
              _inProgress = false;
          };
          while (_iteration)
          {
            if (_inProgress) // wait for the event to be raised
            {
              _counter++;
              if (_counter >= 1000000000)
                Assert.Fail($"The task did not complete successfully. Counter = {_counter}");
            }
            else
            {
              _inProgress = true;
              _buffer.EAPReadProductFromBufferAsync();
            }
          }
          Assert.HasCount(3, _products);
          Assert.IsExactInstanceOfType(_products[0], typeof(Product));
          Assert.IsExactInstanceOfType(_products[1], typeof(Product));
          Assert.IsExactInstanceOfType(_products[2], typeof(Product));
          bool _bufferConsistent = false;
          _buffer.IsConsitent(obj => _bufferConsistent = obj);
          Assert.IsTrue(_bufferConsistent, "Buffer is not consistent");
          Assert.IsGreaterThan(m_LowerBound, _counter, $"Counter = {_counter}");
        }
        Debug.WriteLine($"Empty cycles = {_counter}");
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
        public Product()
        {
          counter++;
        }
      }
      private const int m_LowerBound = 10000;
      #endregion    
    }
  }
}