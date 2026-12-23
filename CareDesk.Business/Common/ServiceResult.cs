using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Common
{
    public class ServiceResult
    {
        public bool IsSuccess { get; protected set; }
        public string? ErrorMessage { get; protected set; }
        public string? SuccessMessage { get; protected set; }
        protected ServiceResult(bool isSuccess, string? errorMessage = null, string? successMessage = null)
        {
            IsSuccess = isSuccess;
            ErrorMessage = errorMessage;
            SuccessMessage = successMessage;
        }

        public static ServiceResult Ok(string? successMessage = null)
            => new(true, errorMessage: null, successMessage: successMessage);

        public static ServiceResult Fail(string errorMessage)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);
            return new(false, errorMessage: errorMessage);
        }
    }

    public class ServiceResult<T> : ServiceResult
    {
        public T? Data { get; private set; }

        private ServiceResult(
            bool isSuccess,
            T? data = default,
            string? errorMessage = null,
            string? successMessage = null)
            : base(isSuccess, errorMessage, successMessage)
        {
            Data = data;
        }

        public static ServiceResult<T> Ok(T data, string? successMessage = null)
            => new(true, data: data, errorMessage: null, successMessage: successMessage);

        public new static ServiceResult<T> Fail(string errorMessage)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);
            return new(false, data: default, errorMessage: errorMessage);
        }
    }
}
