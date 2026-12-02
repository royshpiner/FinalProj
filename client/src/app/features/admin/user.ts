export interface User {
    readonly id: string;
    readonly email: string;
    readonly username: string;
    readonly firstName: string;
    readonly lastName: string;
    readonly roles: readonly string[];
    readonly segments: readonly string[];
  }