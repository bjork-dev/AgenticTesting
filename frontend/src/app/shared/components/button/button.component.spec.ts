import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ZardButtonComponent } from './button.component';

@Component({
  imports: [ZardButtonComponent],
  template: `
    <z-button (click)="activate()">Custom button</z-button>
    <a z-button (click)="activate()">Anchor button</a>
    <z-button [zDisabled]="true" (click)="activate()">Disabled button</z-button>
  `,
})
class ButtonHostComponent {
  activationCount = 0;

  activate(): void {
    this.activationCount++;
  }
}

describe('ZardButtonComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ButtonHostComponent],
    }).compileComponents();
  });

  it('activates generic button hosts with Enter and Space using native key timing', () => {
    const fixture = TestBed.createComponent(ButtonHostComponent);
    fixture.detectChanges();
    const customButton = fixture.nativeElement.querySelector('z-button') as HTMLElement;
    const anchorButton = fixture.nativeElement.querySelector('a[z-button]') as HTMLElement;

    for (const button of [customButton, anchorButton]) {
      expect(button.getAttribute('role')).toBe('button');
      expect(button.getAttribute('tabindex')).toBe('0');

      const beforeEnter = fixture.componentInstance.activationCount;
      const enter = dispatchKey(button, 'keydown', 'Enter');
      expect(enter.defaultPrevented).toBe(true);
      expect(fixture.componentInstance.activationCount).toBe(beforeEnter + 1);

      const spaceDown = dispatchKey(button, 'keydown', ' ');
      expect(spaceDown.defaultPrevented).toBe(true);
      expect(fixture.componentInstance.activationCount).toBe(beforeEnter + 1);

      const spaceUp = dispatchKey(button, 'keyup', ' ');
      expect(spaceUp.defaultPrevented).toBe(true);
      expect(fixture.componentInstance.activationCount).toBe(beforeEnter + 2);
    }
  });

  it('does not activate a disabled generic host from the keyboard', () => {
    const fixture = TestBed.createComponent(ButtonHostComponent);
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector(
      'z-button[aria-disabled="true"]',
    ) as HTMLElement;

    dispatchKey(button, 'keydown', 'Enter');
    dispatchKey(button, 'keydown', ' ');
    dispatchKey(button, 'keyup', ' ');

    expect(fixture.componentInstance.activationCount).toBe(0);
  });
});

function dispatchKey(element: HTMLElement, type: 'keydown' | 'keyup', key: string): KeyboardEvent {
  const event = new KeyboardEvent(type, { key, bubbles: true, cancelable: true });
  element.dispatchEvent(event);
  return event;
}
