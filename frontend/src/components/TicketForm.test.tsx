import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { TicketForm } from "./TicketForm";

describe("TicketForm", () => {
  it("disables the button until a title is typed", async () => {
    render(<TicketForm onCreate={async () => {}} />);
    const button = screen.getByRole("button", { name: /create ticket/i });
    expect(button).toBeDisabled();
    await userEvent.type(screen.getByLabelText(/what do you need/i), "VPN broken");
    expect(button).toBeEnabled();
  });

  it("sends trimmed values and clears the form", async () => {
    const onCreate = vi.fn(async () => {});
    render(<TicketForm onCreate={onCreate} />);
    await userEvent.type(screen.getByLabelText(/what do you need/i), "  Need access  ");
    await userEvent.click(screen.getByRole("button", { name: /create ticket/i }));
    expect(onCreate).toHaveBeenCalledWith("Need access", "");
    expect(screen.getByLabelText(/what do you need/i)).toHaveValue("");
  });

  it("shows an error message when creation fails", async () => {
    render(<TicketForm onCreate={async () => { throw new Error("Title is required."); }} />);
    await userEvent.type(screen.getByLabelText(/what do you need/i), "x");
    await userEvent.click(screen.getByRole("button", { name: /create ticket/i }));
    expect(await screen.findByRole("alert")).toHaveTextContent("Title is required.");
  });
});
