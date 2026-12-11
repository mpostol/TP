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
using System.Linq;

namespace TP.ConcurrentProgramming.Fundamentals
{
  public class ProductsBuffer<Type> : IDisposable
  {
    /// <summary>
    /// Producer constructor. It creates a producer that generates products of type T using the provided factory. 
    /// The producer uses a timer to periodically generate products and store them in a buffer. 
    /// The buffer is managed using a critical section to ensure thread safety during product generation and retrieval.
    /// </summary>
    /// <param name="factory">
    /// The factory used to create products of type T.
    /// </param>
    public ProductsBuffer(IProductFactory<Type> factory)
    {
      m_CriticalSection = new CriticalSection<Type>(factory);
      m_Timer = new Timer(x => m_CriticalSection.AddProductToBuffer(), null, 0, 200);
    }

    #region Task-based Asynchronous Pattern (TAP)

    public async Task<Type> TPAReadProductBufferAsync()
    {
      return await Task.Run(m_CriticalSection.ReadProductFromBuffer);
    }

    #endregion Task-based Asynchronous Pattern (TAP)

    #region Event-based Asynchronous Pattern (EAP)

    public event EventHandler<InstanceCreationCompletedEventArgs<Type>>? ReadProductFromBufferCompleted;

    public void EAPReadProductFromBufferAsync()
    {
      ThreadPool.QueueUserWorkItem(x =>
      {
        Type _product = m_CriticalSection.ReadProductFromBuffer();
        ReadProductFromBufferCompleted?.Invoke(this, new InstanceCreationCompletedEventArgs<Type>(_product));
      }
      );
    }

    #endregion Event-based Asynchronous Pattern (EAP)
    #region IDisposable Support

    private bool disposedValue = false; // To detect redundant calls

    protected virtual void Dispose(bool disposing)
    {
      if (disposedValue)
        return;
      if (disposing)
      {
        m_Timer.Dispose();
        m_CriticalSection.Dispose();
      }
      disposedValue = true;
    }

    // This code added to correctly implement the disposable pattern.
    public void Dispose()
    {
      // Do not change this code. Put cleanup code in Dispose(bool disposing) above.
      Dispose(true);
    }

    #endregion IDisposable Support

    #region debug instrumentation

    [Conditional("DEBUG")]
    public void IsConsitent(Action<bool> debugCheckConsistency)
    {
      debugCheckConsistency(m_CriticalSection.Isconsitent());
    }

    #endregion

    #region private

    private Timer m_Timer;
    private CriticalSection<Type> m_CriticalSection;

    private class CriticalSection<ProductType> : IDisposable
    {
      public CriticalSection(IProductFactory<ProductType> factory)
      {
        m_Factory = factory ?? throw new ArgumentNullException(nameof(factory));
      }
      /// <summary>
      /// Generates a product and adds it to the buffer. If the buffer is full, it waits until at least one product is removed.
      /// </summary>
      /// <exception cref="ApplicationException">Error occurred while generating a product or introducing it to the buffer</exception>
      internal void AddProductToBuffer()
      {
        ProductType product = m_Factory.Create();       // Generate a product using the provided factory.
        if (product is null)                            // Check if the product is null, which indicates an error in the product generation.
          throw new ApplicationException($"{nameof(product)} is null");
        m_BufferIsFull.Wait();                          //Buffer is full so wait as long as at least one product from the buffer will be removed.
        Monitor.Enter(m_CriticalSectionLockObject);     //Enter the critical section to ensure that only one thread can be inside the critical section at a time.
        try
        {
          if ((m_WriteIndex < 0) || (m_WriteIndex >= m_Capacity))
            throw new ApplicationException("Index of the product to be written is invalid");
          m_productsBuffer[m_WriteIndex] = product;
          m_WriteIndex = (m_WriteIndex + 1) % m_Capacity;
          m_BufferIsNotEmpty.Release();
        }
        finally
        {
          Monitor.Exit(m_CriticalSectionLockObject); //Exit the critical section to allow other threads to enter the critical section.
        }

      }

      internal ProductType ReadProductFromBuffer()
      {
        m_BufferIsNotEmpty.Wait();                   //Buffer is empty so wait as long as at least one product will be added to the buffer.
        Monitor.Enter(m_CriticalSectionLockObject);  //Enter the critical section to ensure that only one thread can be inside the critical section at a time.
        try
        {
          if ((m_ReadIndex < 0) || (m_ReadIndex >= m_Capacity))
            throw new ApplicationException("Index of the product to be read is invalid");
          ProductType _product = m_productsBuffer[m_ReadIndex];
          m_ReadIndex = (m_ReadIndex + 1) % m_Capacity;
          m_BufferIsFull.Release();                  // Wake up the thread that is waiting for at least one product to be removed from the buffer, if applicable.
          if (_product is null)                      // Check if the product is null, which indicates an error in the buffer management.
            throw new ApplicationException($"{nameof(_product)} is null");
          return _product;
        }
        finally
        {
          Monitor.Exit(m_CriticalSectionLockObject);  //Exit the critical section to allow other threads to enter the critical section.
        }
      }

      public void Dispose()
      {
        m_BufferIsFull.Dispose();
        m_BufferIsNotEmpty.Dispose();
      }
      internal bool Isconsitent()
      {
        return m_productsBuffer.IndexedBufferConsistent;
      }

      #region private instrumentation
      private class IndexedBuffer<TBuffer>
      {
        public IndexedBuffer(int capacity)
        {
          _dane = new TBuffer[capacity];
        }
        public TBuffer this[int index]
        {
          get { return _dane[index]; }
          set { _dane[index] = value; }
        }

        public bool IndexedBufferConsistent 
        {
          get
          {
            return (_dane[0].GetType() != typeof(TBuffer));  //The buffer is consistent if the first element is not of the default type, indicating that it has been populated with valid products.
          }
        } 

        private readonly TBuffer[] _dane;
      }
      private const int m_Capacity = 10;
      private int m_WriteIndex = 0;
      private int m_ReadIndex = 0;
      private readonly IndexedBuffer<ProductType> m_productsBuffer = new(m_Capacity);
      private readonly SemaphoreSlim m_BufferIsFull = new(initialCount: m_Capacity);
      private readonly SemaphoreSlim m_BufferIsNotEmpty = new(initialCount: 0);
      private readonly object m_CriticalSectionLockObject = new();
      private readonly IProductFactory<ProductType> m_Factory;
      #endregion
    }

    #endregion private
  }

  public class InstanceCreationCompletedEventArgs<Type> : EventArgs
  {
    public Type Result { get; internal set; }

    public InstanceCreationCompletedEventArgs(Type instance)
    {
      Result = instance;
    }
  }

  public interface IProductFactory<ActualProductType>
  {
    ActualProductType Create();
  }
}
