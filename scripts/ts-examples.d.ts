// Stand-ins for scripts/check-typescript.mjs. Many TypeScript examples in
// docs/typescript/ use these names without declaring them, the way a short
// example on a page does. Every block is checked as its own module, so a block
// that declares one of these names itself (interface User, const users) uses
// its own version.
//
// Keep the stand-ins small and give them real types, never `any`, so a wrong
// property or a wrong argument in an example still fails the check. A name
// that only one block needs, or that clashes with a name in the DOM library
// (such as `name`), goes in a ts-context comment above that block instead.

interface User {
  id: string;
  name: string;
  age: number;
  active: boolean;
  country: string;
}

interface Order {
  id: string;
  total: number;
}

interface Customer {
  name: string;
  order?: Order;
}

interface Page {
  items: string[];
}

interface Settings {
  theme?: string;
}

// The union from "Discriminated unions" in 05-unions-and-narrowing.md, which
// the later blocks on that page use.
type Shape =
  | { kind: "circle"; radius: number }
  | { kind: "square"; side: number };

declare class HttpError extends Error {
  constructor(status: number, message?: string);
  readonly status: number;
}

declare const users: User[];
declare const user: User;
declare const customer: Customer | undefined;
declare const order: Order;
declare const shape: Shape;
declare const items: string[];
declare const words: string[];
declare const first: number[];
declare const second: number[];
declare const point: [number, number];
declare const value: unknown;
declare const text: string;
declare const input: string;
declare const id: string;
declare const url: string;
declare const cancelButton: HTMLButtonElement;

declare function fetchUser(id: string): Promise<User>;
declare function getUser(id: string): Promise<User>;
declare function getOrders(userId: string): Promise<Order[]>;
declare function fromCache(): Promise<string>;
declare function fromApi(): Promise<string>;
declare function fetchPage(page: number): Promise<Page>;
declare function download(
  url: string,
  signal?: AbortSignal
): Promise<void>;
declare function loadSettings(): Settings;
// The same shape as Result<number> in the block that calls it
declare function parseAge(
  input: string
): { ok: true; value: number } | { ok: false; error: string };
