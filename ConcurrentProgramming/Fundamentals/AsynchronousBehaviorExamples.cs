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

namespace TP.ConcurrentProgramming.Fundamentals
{
  public class Producer<T> : IDisposable
  {
    /// <summary>
    /// Producer constructor. It creates a producer that generates products of type T using the provided factory. 
    /// The producer uses a timer to periodically generate products and store them in a buffer. 
    /// The buffer is managed using a critical section to ensure thread safety during product generation and retrieval.
    /// </summary>
    /// <param name="factory">
    /// The factory used to create products of type T.
    /// </param>
    public Producer(IProductFactory<T> factory)
    {
      m_CriticalSection = new CriticalSection<T>(factory);
      m_Timer = new Timer(x => m_CriticalSection.AddProductToBuffer(), null, 0, 200);
    }

    #region Task-based Asynchronous Pattern (TAP)

    public async Task<T> TPAReadProductBufferAsync()
    {
      return await Task.Run(m_CriticalSection.ReadProductFromBuffer);
    }

    #endregion Task-based Asynchronous Pattern (TAP)

    #region Event-based Asynchronous Pattern (EAP)

    public event EventHandler<InstanceCreationCompletedEventArgs<T>>? ReadProductFromBufferCompleted;

    public void EAPReadProductFromBufferAsync()
    {
      ThreadPool.QueueUserWorkItem(x =>
      {
        T _product = m_CriticalSection.ReadProductFromBuffer();
        ReadProductFromBufferCompleted?.Invoke(this, new InstanceCreationCompletedEventArgs<T>(_product));
      }
      );
    }

    #endregion Event-based Asynchronous Pattern (EAP)

    #region Asynchronous Programming Model Pattern (APM) - considers APM a legacy pattern. For new development, use the Task-based Asynchronous Pattern (TAP) with async and await.)

    //public IAsyncResult BeginReadKeyFromKeyboardBuffer(AsyncCallback callback, object parameter)
    //{
    //  m_Caller = m_CriticalSection.ReadKeyFromKeyboardBuffer;
    //  return m_Caller.BeginInvoke(callback, parameter);
    //}

    //public T EndReadKeyFromKeyboardBuffer(IAsyncResult result)
    //{
    //  return m_Caller.EndInvoke(result);
    //}

    #endregion Asynchronous Programming Model  Pattern (APM)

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

    #region private

    private delegate T AsyncMethodCaller();
    private Timer m_Timer;
    private CriticalSection<T> m_CriticalSection;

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
        ProductType product = m_Factory.Create(); // Generate a product using the provided factory.
        if (!m_BufferIsFull.WaitOne())            //Buffer is full so wait as long as at least one product from the buffer will be removed.
          throw new ApplicationException("error while waiting as long as the buffer will not be full");
        Monitor.Enter(m_CriticalSectionLock);     //Enter the critical section to ensure that only one thread can be inside the critical section at a time.
        try
        {
          if (m_numberOfProductsInBuffer >= m_Capacity)
            throw new ApplicationException("Number of products in buffer is invalid");
          m_productsBuffer[m_WriteIndex] = product;
          m_WriteIndex = (m_WriteIndex + 1) % m_Capacity;
          m_numberOfProductsInBuffer++;
          if (m_numberOfProductsInBuffer == m_Capacity)
            if (!m_BufferIsFull.Reset())         //Reset the event to indicate that the buffer is full
              throw new ApplicationException("Error occurred while resetting the buffer is full event");
          if (m_numberOfProductsInBuffer > m_Capacity)
            throw new ApplicationException("Number of products in buffer is invalid");
          if (!m_BufferIsNotEmpty.Set())          //Wake up the thread that is waiting for at least one product to be added to the buffer if applicable.
            throw new ApplicationException("Error occurred while setting the buffer is not empty event");
        }
        finally
        {
          Monitor.Exit(m_CriticalSectionLock);    //Exit the critical section to allow other threads to enter the critical section.
        }

      }

      internal ProductType ReadProductFromBuffer()
      {
        m_BufferIsNotEmpty.WaitOne();
        Monitor.Enter(m_CriticalSectionLock); //Enter the critical section to ensure that only one thread can be inside the critical section at a time.
        try
        {
          if (m_numberOfProductsInBuffer > m_Capacity || m_numberOfProductsInBuffer <= 0)
            throw new ApplicationException($"{m_ReadIndex}, {m_WriteIndex}, {m_numberOfProductsInBuffer} - Number of products in buffer is invalid");
          if ((m_ReadIndex < 0) || (m_ReadIndex >= m_Capacity))
            throw new ApplicationException("Index of the product to be read is invalid");
          ProductType _product = m_productsBuffer[m_ReadIndex];
          m_ReadIndex = (m_ReadIndex + 1) % m_Capacity;
          m_numberOfProductsInBuffer--;
          if (m_numberOfProductsInBuffer == 0)
            m_BufferIsNotEmpty.Reset();         // Reset the event to indicate that the buffer is empty
          if (m_numberOfProductsInBuffer < 0)
            throw new ApplicationException($"nameof{m_numberOfProductsInBuffer} - number of products cannot be negative.");
          if (!m_BufferIsFull.Set())            // Wake up the thread that is waiting for at least one product to be removed from the buffer, if applicable.
            throw new ApplicationException();
          if (_product is null)
            throw new ApplicationException($"{nameof(_product)} is null");
          return _product;
        }
        finally
        {
          Monitor.Exit(m_CriticalSectionLock);  //Exit the critical section to allow other threads to enter the critical section.
        }
      }

      public void Dispose()
      {
        m_BufferIsFull.Dispose();
        m_BufferIsNotEmpty.Dispose();
      }

      #region private instrumentation
      private class IndexedBuffer<Type>
      {
        public IndexedBuffer(int capacity)
        {
          _dane = new Type[capacity];
        }
        public Type this[int index]
        {
          get { return _dane[index]; }
          set { _dane[index] = value; }
        }
        private readonly Type[] _dane;
      }
      private const int m_Capacity = 10;
      private int m_WriteIndex = 0;
      private int m_ReadIndex = 0;
      private long m_numberOfProductsInBuffer = 0;
      private readonly IndexedBuffer<ProductType> m_productsBuffer = new(m_Capacity);
      private readonly ManualResetEvent m_BufferIsFull = new(initialState: true);
      private readonly ManualResetEvent m_BufferIsNotEmpty = new(initialState: false);
      private readonly object m_CriticalSectionLock = new();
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
