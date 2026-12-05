export class ApiError extends Error {
  readonly status: number;
  readonly code: string;
  readonly fieldErrors: Record<string, string[]>;

  constructor(status: number, code: string, message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.fieldErrors = fieldErrors;
  }

  static async fromResponse(response: Response): Promise<ApiError> {
    let code = `HTTP_${response.status}`;
    let message = response.statusText || 'Request failed';
    let fieldErrors: Record<string, string[]> = {};
    try {
      const problem = (await response.json()) as {
        code?: string;
        title?: string;
        errors?: Record<string, string[]>;
      };
      if (problem.code) code = problem.code;
      if (problem.title) message = problem.title;
      if (problem.errors) fieldErrors = problem.errors;
    } catch {
      // not a problem+json body (e.g. 401/403/429 from middleware)
      if (response.status === 401) code = 'UNAUTHORIZED';
      if (response.status === 403) code = 'FORBIDDEN';
      if (response.status === 429) code = 'RATE_LIMITED';
    }
    return new ApiError(response.status, code, message, fieldErrors);
  }

  get isConflict(): boolean {
    return this.status === 409;
  }
}
